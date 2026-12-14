using System.Globalization;
using System.Text;
using CsCheck;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>G96. Enumerate the shipping registry so additions require a corpus entry and working behavior.</summary>
public sealed class TranslationFuzzTests
{
    private static string Seed => Environment.GetEnvironmentVariable("REGFORGE_FUZZ_SEED") ?? "0N0XIzNsQ0O2";
    private static int Iterations
    {
        get
        {
            int n = int.Parse(Environment.GetEnvironmentVariable("REGFORGE_FUZZ_ITERATIONS") ?? "24", CultureInfo.InvariantCulture);
            return n is >= 1 and <= 100000 ? n : throw new ArgumentOutOfRangeException(nameof(Iterations));
        }
    }

    /// <summary>Public data source for all input adapters, including aliases and opt-in tool boundaries.</summary>
    public static IEnumerable<object[]> Readers => TranslationRegistry.Standard().Inputs.Select(x => new object[] { x });
    /// <summary>Public data source for all serialization targets.</summary>
    public static IEnumerable<object[]> Writers => TranslationRegistry.Standard().Outputs.Select(x => new object[] { x });

    private static byte[] Example(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,
        "..", "..", "..", "..", "..", "examples", "interchange", name));

    private static byte[] Corpus(string id)
    {
        if (id == "xlsx")
        {
            using var book = ExchangeTests.Workbook(false);
            return book.ToArray();
        }
        if (id is "sv" or "v" or "hdl") return Example("channels.sv");
        if (id is "rfg" or "cameo") return Example("channels.rfg");
        if (id == "svd") return Example("nested.svd");
        if (id == "ipxact") return Example("nested.ipxact.xml");
        if (id == "csv") return Example("channels.csv");
        if (id is "reggen-json" or "opentitan-full") return Example("channels.reggen.json");
        if (id == "systemrdl2") return Example("channels.rdl");
        return Encoding.UTF8.GetBytes(id switch
        {
            "rdl" or "systemrdl" or "peakrdl" =>
                "addrmap unit { reg { field { sw=rw; hw=r; } value[7:0] = 4; } ctrl @ 0; };",
            "toml" or "hdl-registers" or "hdl_registers" =>
                "[ctrl]\nmode = \"r_w\"\n[ctrl.value]\ntype = \"bit_vector\"\nwidth = 8\ndefault_value = \"00000100\"\n",
            "hjson" or "opentitan" or "reggen" => """
                {name: "unit", regwidth: "32", registers: [
                  {name: "CTRL", fields: [
                    {bits: "7:0", name: "VALUE", swaccess: "rw", hwaccess: "hro", resval: "4"}
                  ]}
                ]}
                """,
            "json" => """
                {"name":"unit","registers":[{"name":"CTRL","fields":[{"name":"VALUE","lsb":0,"msb":7,"reset":4}]}]}
                """,
            "exchange" => """
                {"version":1,"name":"unit","width":32,"big":false,"properties":{},
                 "registers":[{"name":"CTRL","offset":0,"width":32,"parents":[],
                 "fields":[{"name":"VALUE","lsb":0,"msb":7,"reset":4,"rdl":{"sw":"rw","hw":"r"}}]}]}
                """,
            "yaml" or "yml" => """
                name: unit
                data_width: 32
                registers:
                  - name: CTRL
                    offset: 0
                    fields:
                      - name: VALUE
                        bits: "7:0"
                        access: rw
                        reset: 4
                """,
            "vhd" or "vhdl" =>
                "-- @regforge_block name=\"unit\" data_width=32\nsignal cfg : std_logic_vector(7 downto 0); -- @regforge RW reset=4\n",
            _ => throw new InvalidDataException($"Add a positive seed for importer {id}.")
        });
    }

    private static TranslationResult Run(string id, byte[] data, string target = "exchange", TranslationOptions? options = null)
    {
        using var stream = new MemoryStream(data, writable: false);
        var result = TranslationRegistry.Standard().Translate(stream, id, target, options ?? new("unit." + id));
        Assert.True(stream.CanRead);
        if (result.Success)
        {
            Assert.False(string.IsNullOrWhiteSpace(result.Output));
            if (options?.AllowLoss != true) Assert.Empty(result.Losses);
        }
        else
        {
            Assert.Null(result.Output);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
        }
        return result;
    }

    [Theory]
    [MemberData(nameof(Readers))]
    public void MutatedDocumentsYieldReviewedMapsOrStructuredFailure(string id)
    {
        var data = Corpus(id);
        bool external = id is "systemrdl2" or "opentitan-full";
        var baseline = Run(id, data, options: new("unit." + id, AllowLoss: true));
        if (external) Assert.Contains("--tool", baseline.Error!);
        else Assert.True(baseline.Success, baseline.Error);
        Assert.False(Run(id, []).Success);
        var changes = from at in Gen.Int[0, data.Length - 1]
                      from mode in Gen.Int[0, 3]
                      select (at, mode);
        changes.Sample(change =>
        {
            // Truncate archives rather than corrupting compression metadata or sizing fields.
            byte[] input = (id == "xlsx" ? 0 : change.mode) switch
            {
                0 => data[..change.at],
                1 => [.. data[..change.at], .. data[(change.at + 1)..]],
                2 => [.. data[..change.at], (byte)'?', .. data[(change.at + 1)..]],
                _ => [.. data[..change.at], (byte)'\n', .. data[change.at..]]
            };
            var result = Run(id, input);
            if (external) Assert.Contains("--tool", result.Error!);
            if (!result.Success) return;
            // Whitespace and edits to ignored comments may remain valid. Require a complete,
            // stable map after re-reading the strict output rather than blanket rejection.
            var roundtrip = Run("exchange", Encoding.UTF8.GetBytes(result.Output!));
            Assert.True(roundtrip.Success, roundtrip.Error);
            Assert.Equal(result.Output, roundtrip.Output);
        }, iter: Iterations, seed: Seed, threads: 1);
    }

    [Theory]
    [MemberData(nameof(Writers))]
    public void GeneratedWordsKeepGeometryAndResetOrDiscloseLoss(string target)
    {
        var words = from width in Gen.Int[1, 16]
                    from raw in Gen.Int[0, 65535]
                    select (width, raw);
        // Vendor packagers run the audited AXI HDL flow with external tools on each case.
        int count = target is "vivado" or "platform-designer" ? Math.Min(3, Iterations) : Iterations;
        words.Sample(word =>
        {
            int reset = word.raw & ((1 << word.width) - 1);
            var input = Encoding.UTF8.GetBytes($$"""
                @regblock(name = "unit", data_width = 32, addr_width = 12, bus = "direct,axi4_lite", auto_health = false)
                block unit {
                  @reg(offset = 0)
                  reg CTRL { field VALUE [{{word.width - 1}}:0] : rw = {{reset}}, hw = r }
                }
                """);
            var options = new TranslationOptions("unit.rfg", Compatible: "example,unit", BaseAddress: 0x10000, Size: 4096);
            var result = Run("rfg", input, target, options);
            if (!result.Success)
            {
                Assert.True(result.Losses.Count != 0 && result.Error!.StartsWith("TR201", StringComparison.Ordinal), result.Error);
                var approved = Run("rfg", input, target, options with { AllowLoss = true });
                Assert.True(approved.Success, approved.Error);
                Assert.Equal(result.Losses, approved.Losses);
                return;
            }
            if (target == "dtsi") Assert.Contains("unit@10000", result.Output!);
            else if (target is "vivado" or "platform-designer") Assert.Contains("unit_axi4_lite", result.Output!);
            else
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(result.Output!));
                var map = TranslationRegistry.Standard().Read(target, stream, options);
                var register = Assert.Single(map.Block.Registers);
                var field = Assert.Single(register.Fields);
                Assert.Equal(0UL, register.Offset);
                Assert.Equal(0, field.Lsb);
                Assert.Equal(word.width - 1, field.Msb);
                Assert.Equal((ulong)reset, field.ResetValue);
            }
        }, iter: count, seed: Seed, threads: 1);
    }

    [InteropTool("REGFORGE_RDL_PYTHON")]
    public void ElaboratedSystemRdlCorpus() => External("systemrdl2", "REGFORGE_RDL_PYTHON", Corpus("systemrdl2"));

    [InteropTool("REGFORGE_REGTOOL", "REGFORGE_REGTOOL_INPUT")]
    public void UpstreamOpenTitanCorpus() => External("opentitan-full", "REGFORGE_REGTOOL",
        File.ReadAllBytes(Environment.GetEnvironmentVariable("REGFORGE_REGTOOL_INPUT")!));

    private static void External(string id, string variable, byte[] valid)
    {
        var options = new TranslationOptions(AllowLoss: true, Tool: Environment.GetEnvironmentVariable(variable));
        var control = Run(id, valid, options: options);
        Assert.True(control.Success, control.Error);
        Assert.False(Run(id, [], options: options).Success);
        // External compilers require one process per case. Keep that opt-in campaign bounded.
        Gen.Int[1, valid.Length - 1].Sample(n =>
        {
            _ = Run(id, valid[..n], options: options);
        }, iter: Math.Min(Iterations, 8), seed: Seed, threads: 1);
    }
}
