using System.Text.Json.Nodes;
using CsCheck;
using RegForge.Core;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Validation;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Require both correct consumer-visible values and the expected audit failure on controlled corruption.</summary>
public sealed class AuditBoundaryTests
{
    [Fact]
    public void UartYamlReachesHostAndCompilerWithItsProtectionAndEffects()
    {
        string source = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "examples", "05_uart_peripheral.yaml");
        var result = RegForgePipeline.RunFromFile(source, EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        string manifest = Assert.Single(result.Files).Content;

        // Use the example's specified values, not a second serialization of the
        // potentially corrupted compiler model, as the common oracle.
        var host = RegMapManifest.LoadFromJson(manifest);
        Assert.Equal("parityeven", host.GetRegister("BAUD_DIV").Hardening);
        Assert.Equal(434UL, host.GetRegister("BAUD_DIV").ResetValue);
        var sticky = host.GetRegister("STATUS").GetField("FRAME_ERR");
        Assert.Equal((4UL, "w1c", "set"), (sticky.Mask, sticky.Access, sticky.HwAccess));

        var (replay, diagnostics) = SpecImporters.ParseJson(manifest);
        Assert.Empty(diagnostics);
        foreach (var block in new[] { result.Block, replay })
        {
            var ctrl = Assert.Single(block.Registers, r => r.Name == "CTRL");
            Assert.Equal((0UL, 3UL, HardeningKind.Tmr, true), (ctrl.Offset, ctrl.ResetValue, ctrl.Hardening, ctrl.Scrub));
            Assert.Null(ctrl.ClockDomain);
            Assert.Equal(12UL, Assert.Single(ctrl.Fields, f => f.Name == "PARITY_MODE").Mask);
            var baud = Assert.Single(block.Registers, r => r.Name == "BAUD_DIV");
            Assert.Equal((4UL, 434UL, HardeningKind.ParityEven), (baud.Offset, baud.ResetValue, baud.Hardening));
            var status = Assert.Single(block.Registers, r => r.Name == "STATUS");
            Assert.Equal(8UL, status.Offset);
            var error = Assert.Single(status.Fields, f => f.Name == "FRAME_ERR");
            Assert.Equal((4UL, FieldAccess.W1c, HwAccess.Set), (error.Mask, error.Access, error.HwAccess));
        }
    }

    [Fact]
    public void ManifestSpellingsRecoverClockDomainsAndProtectionSettings()
    {
        const string source = """
            {"name":"policies","auto_health":false,
             "locks":[{"name":"L","offset":0,"mode":"autorelockafterwrite"},{"name":"M","offset":4,"mode":"lockuntilreset"}],
             "registers":[
              {"name":"A","offset":8,"hardening":"parityodd","write_mask":"upperhalf"},
              {"name":"B","offset":12,"hardening":"secdedhsiao","scrub":true,"scrub_mode":"periodic","scrub_period":71},
              {"name":"C","offset":16,"hardening":"secdedhamming","scrub_mode":"auto"},
              {"name":"D","offset":20,"clock_domain":"adc","cdc":"syncff","cdc_stages":3},
              {"name":"E","offset":24,"clock_domain":"adc","cdc":"togglepulse"},
              {"name":"F","offset":28,"domain":"radio","cdc":"mcphandshake"}]}
            """;
        var (block, diagnostics) = SpecImporters.ParseJson(source);
        Assert.Empty(diagnostics);
        Assert.Equal(new[] { LockMode.AutoRelockAfterWrite, LockMode.LockUntilReset }, block.Locks.Select(l => l.Mode));
        var words = block.Registers.ToDictionary(r => r.Name);
        Assert.Equal(HardeningKind.ParityOdd, words["A"].Hardening);
        Assert.Equal(WriteMaskMode.UpperHalf, words["A"].WriteMask);
        Assert.Equal(HardeningKind.SecdedHsiao, words["B"].Hardening);
        Assert.Equal((true, ScrubMode.Periodic, 71), (words["B"].Scrub, words["B"].ScrubMode, words["B"].ScrubPeriod));
        Assert.Equal((HardeningKind.SecdedHamming, ScrubMode.Auto), (words["C"].Hardening, words["C"].ScrubMode));
        Assert.Equal(("adc", CdcKind.SyncFf, 3), (words["D"].ClockDomain, words["D"].CdcKind, words["D"].CdcStages));
        Assert.Equal(CdcKind.TogglePulse, words["E"].CdcKind);
        Assert.Equal(("radio", CdcKind.McpHandshake), (words["F"].ClockDomain, words["F"].CdcKind));
        foreach (string broken in new[] { source.Replace("upperhalf", "invalid"), source.Replace("periodic", "invalid"),
                     source.Replace("\"domain\":\"radio\"", "\"domain\":\"radio\",\"clock_domain\":\"adc\"") })
        {
            var (_, errors) = SpecImporters.ParseJson(broken);
            Assert.Contains(errors, d => d.Code == "RF200" && d.Severity == DiagnosticSeverity.Error);
        }
    }

    [Fact]
    public void GeneratedAndAuthoredPoliciesHaveTheSameMeaningAndRejectMisspellings()
    {
        // Explicit pairings keep this oracle independent of the enum formatter and importer switches.
        var protection = new[]
        {
            ("none", "none", HardeningKind.None), ("parity_even", "parityeven", HardeningKind.ParityEven),
            ("parity_odd", "parityodd", HardeningKind.ParityOdd), ("secded_hsiao", "secdedhsiao", HardeningKind.SecdedHsiao),
            ("secded_hamming", "secdedhamming", HardeningKind.SecdedHamming), ("tmr", "tmr", HardeningKind.Tmr),
            ("shadowed", "shadow", HardeningKind.Shadow)
        };
        var crossing = new[]
        {
            ("none", "none", CdcKind.None), ("2ff", "syncff", CdcKind.SyncFf),
            ("toggle_pulse", "togglepulse", CdcKind.TogglePulse), ("gray", "gray", CdcKind.Gray),
            ("mcp_handshake", "mcphandshake", CdcKind.McpHandshake), ("bus_mailbox", "mailbox", CdcKind.Mailbox)
        };
        var locking = new[]
        {
            ("sticky", "sticky", LockMode.Sticky), ("auto_relock", "autorelockafterwrite", LockMode.AutoRelockAfterWrite),
            ("regwen", "lockuntilreset", LockMode.LockUntilReset)
        };
        var cases = from h in Gen.Int[0, protection.Length - 1]
                    from c in Gen.Int[0, crossing.Length - 1]
                    from l in Gen.Int[0, locking.Length - 1]
                    from upper in Gen.Bool
                    from stages in Gen.Int[2, 4]
                    from reset in Gen.Int[0, 255]
                    select (h, c, l, upper, stages, reset);
        cases.Sample(t =>
        {
            var (authHardening, hardening, expectedHardening) = protection[t.h];
            var (authCdc, cdc, expectedCdc) = crossing[t.c];
            var (authLock, mode, expectedLock) = locking[t.l];
            string? domain = expectedCdc == CdcKind.None ? null : "sensor_clk";
            foreach (bool emitted in new[] { false, true })
            {
                string Token(string author, string generated)
                {
                    string value = emitted ? generated : author;
                    return t.upper ? value.ToUpperInvariant() : value;
                }
                // The parser reads the policy vocabulary before design-rule checking.
                var root = JsonNode.Parse("""
                    {"name":"policy","auto_health":false,"locks":[{"name":"KEY","offset":8}],
                     "registers":[{"name":"CTRL","offset":0,"fields":[{"name":"VALUE","lsb":0,"width":8}]},
                                  {"name":"STATUS","offset":4}]}
                    """)!;
                var ctrl = root["registers"]![0]!;
                var status = root["registers"]![1]!;
                var key = root["locks"]![0]!;
                ctrl["hardening"] = Token(authHardening, hardening);
                ctrl["fields"]![0]![emitted ? "reset_value" : "reset"] = t.reset;
                status["cdc"] = Token(authCdc, cdc);
                status["cdc_stages"] = t.stages;
                if (emitted) status["clock_domain"] = domain ?? "bus_clk";
                else if (domain != null) status["domain"] = domain;
                key["mode"] = Token(authLock, mode);

                var (block, diagnostics) = SpecImporters.ParseJson(root.ToJsonString());
                Assert.Empty(diagnostics);
                Assert.Equal(expectedHardening, block.Registers[0].Hardening);
                Assert.Equal((ulong)t.reset, block.Registers[0].ResetValue);
                Assert.Equal(expectedCdc, block.Registers[1].CdcKind);
                Assert.Equal(domain, block.Registers[1].ClockDomain);
                Assert.Equal(t.stages, block.Registers[1].CdcStages);
                Assert.Equal(expectedLock, Assert.Single(block.Locks).Mode);

                // Corrupt exactly one legal token. Require its own diagnostic so
                // rejection due to invalid JSON or another field cannot pass.
                foreach (var (node, property, reason) in new[]
                    { (ctrl, "hardening", "hardening"), (status, "cdc", "CDC"), (key, "mode", "lock mode") })
                {
                    string original = node[property]!.GetValue<string>();
                    node[property] = original + "!";
                    var (_, errors) = SpecImporters.ParseJson(root.ToJsonString());
                    var error = Assert.Single(errors);
                    Assert.Equal("RF200", error.Code);
                    Assert.Contains($"Unknown {reason} '{original}!'", error.Message);
                    node[property] = original;
                }
            }
        }, iter: 256, seed: Environment.GetEnvironmentVariable("REGFORGE_FUZZ_SEED") ?? "0N0XIzNsQ0O2", threads: 1);
    }

    [Fact]
    public void FieldAliasesMustAgreeAfterDecoding()
    {
        var cases = from lsb in Gen.Int[0, 8]
                    from width in Gen.Int[8, 16]
                    from reset in Gen.Int[0, 255]
                    from read in Gen.Bool
                    select (lsb, width, reset, read);
        cases.Sample(t =>
        {
            var root = JsonNode.Parse("""
                {"name":"aliases","auto_health":false,"registers":[
                  {"name":"CTRL","offset":0,"fields":[{"name":"MODE","access":"rw"}]}]}
                """)!;
            var field = root["registers"]![0]!["fields"]![0]!;
            field["lsb"] = t.lsb;
            field["width"] = t.width;
            field["msb"] = t.lsb + t.width - 1;
            field["hw"] = t.read ? "r" : "w";
            field["hw_access"] = t.read ? "READ" : "write";
            field["reset"] = $"0x{t.reset:X}";
            field["reset_value"] = t.reset;

            var (block, diagnostics) = SpecImporters.ParseJson(root.ToJsonString());
            Assert.Empty(diagnostics);
            var parsed = Assert.Single(Assert.Single(block.Registers).Fields);
            Assert.Equal((t.lsb, t.lsb + t.width - 1), (parsed.Lsb, parsed.Msb));
            Assert.Equal(t.read ? HwAccess.Read : HwAccess.Write, parsed.HwAccess);
            Assert.Equal((ulong)t.reset << t.lsb, block.Registers[0].ResetValue);

            void Reject(string key, JsonNode bad, string pair)
            {
                var original = field[key]!;
                field[key] = bad;
                var (_, errors) = SpecImporters.ParseJson(root.ToJsonString());
                var error = Assert.Single(errors);
                Assert.Equal("RF200", error.Code);
                Assert.Contains($"Conflicting {pair} on CTRL.MODE.", error.Message);
                field[key] = original;
            }
            Reject("msb", t.lsb + t.width, "width and msb");
            Reject("hw_access", t.read ? "write" : "read", "hw and hw_access");
            Reject("reset_value", t.reset ^ 1, "reset and reset_value");
        }, iter: 128, seed: Environment.GetEnvironmentVariable("REGFORGE_FUZZ_SEED") ?? "0N0XIzNsQ0O2", threads: 1);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"nonsense\"")]
    public void MalformedResetDoesNotAliasZero(string bad)
    {
        string source = """
            {"name":"aliases","registers":[{"name":"CTRL","fields":[
              {"name":"MODE","lsb":0,"width":8,"reset":0,"reset_value":BAD}]}]}
            """.Replace("BAD", bad);
        var (_, diagnostics) = SpecImporters.ParseJson(source);
        var error = Assert.Single(diagnostics);
        Assert.Equal("RF200", error.Code);
        Assert.Contains("Invalid numeric reset", error.Message);
    }

    [Fact]
    public void ValidJsonAndMatchingHashCannotHideAChangedBusOrProtectionPolicy()
    {
        var result = RegForgePipeline.RunFromSource(EndianMatrix.Source(24, true, false, true),
            targets: EmitTargets.RegMapJson);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        var file = Assert.Single(result.Files);
        var original = JsonNode.Parse(file.Content)!;
        AuditReport Inspect(JsonNode node) => DeepAudit.Inspect(result.Block,
            [file with { Content = node.ToJsonString() }], EmitTargets.RegMapJson);

        // A whitespace-only reserialization must pass. Each mutant retains every
        // name, the original schema hash and every other field of that input.
        var control = Inspect(original);
        Assert.True(control.Passed);
        Assert.Equal(new[] { "AUD100", "AUD101", "AUD102", "AUD103" }, control.Checks.Select(c => c.Rule));
        void Reject(Action<JsonNode> corrupt, string evidence)
        {
            var copy = original.DeepClone();
            corrupt(copy);
            Assert.False(JsonNode.DeepEquals(original, copy));
            var report = Inspect(copy);
            var failure = Assert.Single(report.Checks, c => !c.Passed);
            Assert.Equal("AUD103", failure.Rule);
            Assert.Contains(evidence, failure.Evidence);
        }
        foreach (var (key, value) in new[] { ("endian", "little"), ("bus_endian", "big"), ("bit_order", "lsb0") })
            Reject(root => root[key] = value, "Manifest bus geometry");
        Reject(root => root["byte_width"] = 4, "Manifest bus geometry");
        Reject(root => root["addr_width"] = 9, "Manifest bus geometry");
        static JsonNode Data(JsonNode root) => root["registers"]![0]!;
        Reject(root => Data(root)["width"] = 32, "Manifest mismatch for DATA.");
        Reject(root => Data(root)["cdc_stages"] = 7, "Manifest mismatch for DATA.");
        Reject(root => Data(root)["scrub"] = true, "Manifest mismatch for DATA.");
        Reject(root => Data(root)["scrub_mode"] = "periodic", "Manifest mismatch for DATA.");
        Reject(root => Data(root)["scrub_period"] = 91, "Manifest mismatch for DATA.");
        Reject(root => Data(root)["fields"]!.AsArray().Single(f => f!["name"]!.GetValue<string>() == "LOW")!["mask"] = 14,
            "Manifest mismatch for DATA.LOW.");
    }

    [Fact]
    public void WrongThirdLaneMustFailTheActualSatProof()
    {
        var result = RegForgePipeline.RunFromSource(EndianMatrix.Source(24, true, false, true),
            targets: EmitTargets.Verilog);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.True(result.Audit!.Passed);
        var proof = Assert.Single(result.Audit.Checks, c => c.Rule == "AUD104");
        Assert.Contains("SAT byte-lane mask identity", proof.Evidence);
        var core = Assert.Single(result.Files);
        const string correct = "assign wmask[23:16] = {8{wstrb_int[2]}};";
        const string wrong = "assign wmask[23:16] = {8{wstrb_int[1]}};";
        Assert.Contains(correct, core.Content);
        var changed = core with { Content = core.Content.Replace(correct, wrong) };
        var report = DeepAudit.Inspect(result.Block, [changed], EmitTargets.Verilog);
        // A parser failure, missing tool, syntax error or timeout is not a counterexample.
        var failure = Assert.Single(report.Checks, c => !c.Passed);
        Assert.Equal("AUD104", failure.Rule);
        Assert.Contains("yosys failed", failure.Evidence);
        Assert.Contains("proof did fail", failure.Evidence, StringComparison.OrdinalIgnoreCase);
    }
}
