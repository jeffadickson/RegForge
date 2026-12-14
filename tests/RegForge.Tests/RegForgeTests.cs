using RegForge.Core;
using RegForge.Core.Ecc;
using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

public sealed class RegForgeTests
{
    private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Theory]
    [InlineData(8, 5)]
    [InlineData(16, 6)]
    [InlineData(32, 7)]
    [InlineData(64, 8)]
    public void HsiaoCode_ExhaustivelyCorrectsAll1BitAndDetectsAll2BitErrors(int dataBits, int expectedCheckBits)
    {
        var code = HsiaoCode.Create(dataBits);
        Assert.Equal(expectedCheckBits, code.CheckBits);
        ulong mask = dataBits == 64 ? ulong.MaxValue : (1UL << dataBits) - 1UL;
        ulong sample = 0xA5C3_5A96_F012_3456UL & mask;
        uint cb = code.EncodeCheckBits(sample);

        // Zero errors
        var (d0, c0, s0, sbe0, dbe0) = code.Decode(sample, cb);
        Assert.Equal(sample, d0);
        Assert.Equal(cb, c0);
        Assert.Equal(0u, s0);
        Assert.False(sbe0);
        Assert.False(dbe0);

        // Exhaustive 1-bit errors across ALL data + check bits
        int total = code.TotalBits;
        for (int b = 0; b < total; b++)
        {
            ulong corrD = sample;
            uint corrC = cb;
            if (b < dataBits) corrD ^= 1UL << b;
            else corrC ^= 1u << (b - dataBits);

            var (decD, decC, _, sbe, dbe) = code.Decode(corrD, corrC);
            Assert.True(sbe, $"Failed to detect SBE at bit {b} (k={dataBits})");
            Assert.False(dbe, $"False DBE on SBE at bit {b} (k={dataBits})");
            Assert.Equal(sample, decD);
            Assert.Equal(cb, decC);
        }

        // Exhaustive 2-bit errors across ALL pairs (i, j) in codeword!
        for (int i = 0; i < total; i++)
        {
            for (int j = i + 1; j < total; j++)
            {
                ulong corrD = sample;
                uint corrC = cb;
                if (i < dataBits) corrD ^= 1UL << i; else corrC ^= 1u << (i - dataBits);
                if (j < dataBits) corrD ^= 1UL << j; else corrC ^= 1u << (j - dataBits);

                var (_, _, _, sbe, dbe) = code.Decode(corrD, corrC);
                Assert.False(sbe, $"False SBE on 2-bit error ({i},{j}) k={dataBits}");
                Assert.True(dbe, $"Failed to detect DBE on 2-bit error ({i},{j}) k={dataBits}");
            }
        }
    }

    [Fact]
    public void SpacecraftExample_ParsesValidatesAndGeneratesAllArtifacts()
    {
        string path = Path.Combine(RepoRoot, "examples", "01_spacecraft_telemetry.rfg");
        var res = RegForgePipeline.RunFromFile(path, EmitTargets.All);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
        Assert.Equal("spacecraft_ctrl", res.Block.Name);
        Assert.True(res.Block.HasAnyParity);
        Assert.True(res.Block.HasAnySecded);
        Assert.True(res.Block.HasAnyTmr);
        Assert.True(res.Block.HasAnyShadow);
        Assert.True(res.Block.HasAnyLocks);
        Assert.True(res.Block.HasAnyCdc);

        // Ensure all multi-output artifacts are generated
        var relPaths = res.Files.Select(f => f.RelativePath).ToHashSet();
        Assert.Contains("rtl/spacecraft_ctrl_hardening_prims.sv", relPaths);
        Assert.Contains("rtl/spacecraft_ctrl_cdc_prims.sv", relPaths);
        Assert.Contains("rtl/spacecraft_ctrl_regblock.sv", relPaths);
        Assert.Contains("rtl/spacecraft_ctrl_axi4_lite.sv", relPaths);
        Assert.Contains("rtl/spacecraft_ctrl_apb4.sv", relPaths);
        var uart = Assert.Single(res.Files, f => f.RelativePath == "rtl/spacecraft_ctrl_uart_bridge.sv");
        // Mixing blocking frame initialization with clocked updates fails BLKANDNBLK lint.
        Assert.DoesNotMatch(@"\btx_(total|idx)\s*=(?!=)", uart.Content);
        Assert.Matches(@"\btx_total\s*<=\s*r_plen\s*\+\s*8'd9", uart.Content);
        Assert.Matches(@"\btx_idx\s*<=\s*8'd0", uart.Content);
        Assert.Contains("rtl/spacecraft_ctrl_top.sv", relPaths);
        Assert.Contains("tb/spacecraft_ctrl_tb.sv", relPaths);
        Assert.Contains("tb/test_spacecraft_ctrl_cocotb.py", relPaths);
        Assert.Contains("tb/spacecraft_ctrl_SharpTestBench.cs", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_regblock.vfc", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_regblock.cameo", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_axi4_lite.vfc", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_axi4_lite.cameo", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_hardening.vfc", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_tmr_reg.cameo", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_parity_reg.cameo", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_secded_reg.cameo", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_shadow_reg.cameo", relPaths);
        Assert.Contains("formal/spacecraft_ctrl_sva_bind.sv", relPaths);
        Assert.Contains("formal/spacecraft_ctrl.sby", relPaths);
        Assert.Contains("sw/cpp/spacecraft_ctrl_regs.hpp", relPaths);
        Assert.Contains("sw/c/spacecraft_ctrl_regs.h", relPaths);
        Assert.Contains("config/spacecraft_ctrl.regmap.json", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_datasheet.html", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_datasheet.md", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_datasheet.adoc", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_datasheet.rst", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_datasheet.tex", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_registers.csv", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_wavedrom.json", relPaths);
        Assert.Contains("docs/spacecraft_ctrl_ipxact.xml", relPaths);
        Assert.Contains("docs/svg/spacecraft_ctrl_architecture.svg", relPaths);
        Assert.Contains("constraints/spacecraft_ctrl_vivado.xdc", relPaths);
        Assert.Contains("constraints/spacecraft_ctrl_portable.sdc", relPaths);
        Assert.Contains(res.Block.Registers, r => r.Name == "RF_SCRUB_CTRL");
        Assert.True(res.Block.HasAnyExternal);
        Assert.True(res.Block.HasAnyIrq);
    }

    [Fact]
    public void BigEndianMsb0Example_TranslatesBitsAndByteSwaps()
    {
        string path = Path.Combine(RepoRoot, "examples", "02_big_endian_spacewire.rfg");
        var res = RegForgePipeline.RunFromFile(path, EmitTargets.All);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
        Assert.Equal(Endianness.Big, res.Block.Endian);
        Assert.Equal(Endianness.Little, res.Block.BusEndian);
        Assert.True(res.Block.NeedsByteSwap);
        Assert.Equal(BitOrder.Msb0, res.Block.BitOrder);

        var linkCtrl = res.Block.Registers.First(r => r.Name == "LINK_CTRL");
        var startField = linkCtrl.Fields.First(f => f.Name == "LINK_START");
        // MSB0 bit [0] maps to physical Verilog bit [31]!
        Assert.Equal(31, startField.Msb);
        Assert.Equal(31, startField.Lsb);
        var pktTag = linkCtrl.Fields.First(f => f.Name == "PKT_TAG");
        // MSB0 [16:31] maps to physical [15:0]!
        Assert.Equal(15, pktTag.Msb);
        Assert.Equal(0, pktTag.Lsb);
    }

    [Fact]
    public void MultiFormatImporters_SystemRdlAndYamlAndJson_AllCompileCleanly()
    {
        var rdlRes = RegForgePipeline.RunFromFile(Path.Combine(RepoRoot, "examples", "04_sensor_hub.rdl"), EmitTargets.All);
        Assert.False(rdlRes.HasErrors, string.Join('\n', rdlRes.Diagnostics));
        Assert.Equal("sensor_hub", rdlRes.Block.Name);
        Assert.True(rdlRes.Block.HasAnyParity);
        Assert.True(rdlRes.Block.HasAnySecded);

        var yamlRes = RegForgePipeline.RunFromFile(Path.Combine(RepoRoot, "examples", "05_uart_peripheral.yaml"), EmitTargets.All);
        Assert.False(yamlRes.HasErrors, string.Join('\n', yamlRes.Diagnostics));
        Assert.Equal("uart_periph", yamlRes.Block.Name);
        Assert.True(yamlRes.Block.HasAnyTmr);
        Assert.True(yamlRes.Block.HasAnyParity);

        // Round-trip generated .regmap.json back through JSON importer
        string jsonText = yamlRes.Files.First(f => f.RelativePath.EndsWith(".regmap.json")).Content;
        var (jsonBlock, jsonDiags) = SpecImporters.ParseJson(jsonText);
        Assert.Empty(jsonDiags);
        Assert.Equal("uart_periph", jsonBlock.Name);
    }

    [Fact]
    public void Drc_DetectsOverlapsAndInvalidWriteMasksAndMissingLocks()
    {
        string badSpec = """
@regblock(name = "bad_blk", data_width = 32, addr_width = 8)
block bad_blk {
    @reg(offset = 0x00, lock = "NO_SUCH_LOCK", write_mask = "upper_half")
    reg BAD_REG {
        field A [3:0]  : rw = 0
        field B [5:2]  : rw = 0
        field C [20:16]: rw = 0
    }
}
""";
        var res = RegForgePipeline.RunFromSource(badSpec);
        Assert.True(res.HasErrors);
        Assert.Contains(res.Diagnostics, d => d.Code == "DRC030"); // missing lock
        Assert.Contains(res.Diagnostics, d => d.Code == "DRC063"); // overlapping fields
        Assert.Contains(res.Diagnostics, d => d.Code == "DRC053"); // field in upper write-mask half
    }

    [Fact]
    public void CSharpHseClient_ExercisesRfgpPingLocksWriteMasksShadowAndHealth()
    {
        string path = Path.Combine(RepoRoot, "examples", "01_spacecraft_telemetry.rfg");
        var res = RegForgePipeline.RunFromFile(path, EmitTargets.RegMapJson);
        Assert.False(res.HasErrors);

        string json = res.Files.Single().Content;
        var manifest = RegMapManifest.LoadFromJson(json);
        using var sim = new InMemorySimTransport(manifest);
        using var client = new RegForgeClient(manifest, sim);

        // 1. PING verifies exact schema hash
        var ping = client.Ping();
        Assert.True(ping.SchemaMatchesManifest);
        Assert.Equal(res.Block.SchemaHash, ping.SchemaHash);

        // 2. Writing locked TMR register without unlock fails cleanly
        Assert.Throws<InvalidOperationException>(() => client.WriteRegister("FLIGHT_CTRL", 0x0000_1205, autoUnlock: false));

        // 3. Auto-unlock runs 2-step sequence and writes successfully; auto-relocks afterwards!
        client.WriteRegister("FLIGHT_CTRL", 0x0000_4205, autoUnlock: true);
        Assert.Equal(0x0000_4205UL, client.ReadRegister("FLIGHT_CTRL"));
        Assert.Throws<InvalidOperationException>(() => client.WriteRegister("FLIGHT_CTRL", 0x0000_0001, autoUnlock: false));

        // 4. Atomic upper-half write-mask updates ONLY selected bits!
        Assert.Equal(0x530UL, client.ReadRegister("GPIO_ATOMIC"));
        client.WriteField("GPIO_ATOMIC", "HEATERS", 0xA);
        Assert.Equal(0x53AUL, client.ReadRegister("GPIO_ATOMIC"));
        Assert.Equal(0xAUL, client.ReadField("GPIO_ATOMIC", "HEATERS"));
        Assert.Equal(0x3UL, client.ReadField("GPIO_ATOMIC", "PWR_RAILS"));

        // 5. Shadowed dual-write commits cleanly via client.WriteRegister
        client.WriteRegister("PYRO_ARM", 0x0001_BEEF);
        Assert.Equal(0x0001_BEEFUL, client.ReadRegister("PYRO_ARM"));

        // 6. Burst read across repeated channel bank CH_0..CH_3
        var bank = client.BurstRead(0x040, 4, increment: true);
        Assert.Equal(4, bank.Length);
        Assert.All(bank, v => Assert.Equal(0xFE00_0100UL, v));

        // 7. Corrupted RFGP CRC frame returns ST_ERR_CRC
        var badFrame = RfgpProtocol.EncodeFrame(7, RfgpCommand.Ping, ReadOnlySpan<byte>.Empty);
        badFrame[^1] ^= 0xFF;
        var errResp = RfgpProtocol.DecodeFrame(sim.ExchangeFrame(badFrame));
        Assert.Equal((byte)RfgpStatus.ErrCrc, errResp.Payload[0]);

        // 8. Simulated SEU telemetry reported in HEALTH + ECC scrub trigger + snapshot diff
        var baseline = client.DumpAll();
        sim.InjectSimulatedSeu("NAV_GAIN", "sbe");
        var health = client.ReadHealth();
        Assert.False(health.IsHealthy);
        Assert.Equal(1, health.SecdedSbe);
        client.TriggerEccScrub();
        var diffs = client.DiffAgainstSnapshot(baseline);
        Assert.True(diffs.ContainsKey("RF_HEALTH_FLAGS"));
    }

    [Fact]
    public void SelectiveMultiOutput_EmitsOnlyRequestedTargets()
    {
        string path = Path.Combine(RepoRoot, "examples", "03_minimal_direct.rfg");
        var targets = RegForgePipeline.ParseTargets("verilog,cpp,json");
        var res = RegForgePipeline.RunFromFile(path, targets);
        Assert.False(res.HasErrors);
        Assert.Equal(3, res.Files.Count);
        Assert.Contains(res.Files, f => f.Category == "rtl");
        Assert.Contains(res.Files, f => f.Category == "cpp");
        Assert.Contains(res.Files, f => f.Category == "config");
    }

    [Fact]
    public void Watchdog3ByteTimedSequenceLock_Computes60sWindowAndGeneratesCleanly()
    {
        string path = Path.Combine(RepoRoot, "examples", "06_watchdog_seq_lock.rfg");
        var res = RegForgePipeline.RunFromFile(path, EmitTargets.All);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
        var wdtLock = res.Block.FindLock("WDT_LOCK")!;
        Assert.Equal(8, wdtLock.KeyWidth);
        Assert.Equal([0xA5UL, 0x5AUL, 0xC3UL], wdtLock.Keys);
        Assert.Equal(24UL, wdtLock.SeqTimeoutCycles);
        Assert.Equal(40UL, wdtLock.TimeoutCycles);

        var prescaleLock = res.Block.FindLock("WDT_PRESCALE_LOCK")!;
        Assert.Equal(500_000UL, prescaleLock.SeqTimeoutCycles);     // 10 ms @ 50 MHz
        Assert.Equal(3_000_000_000UL, prescaleLock.TimeoutCycles);  // 60 s @ 50 MHz
    }

    [Theory]
    [InlineData("peakrdl", "peakrdl_spi.rdl", "peakrdl_spi")]
    [InlineData("hdl-registers", "hdl_registers_dma.toml", "hdl_registers_dma")]
    [InlineData("opentitan", "opentitan_aes.hjson", "opentitan_crypto")]
    public void Top3UtilityTranslators_CSharp_TranslateToCameoRegAndCompileCleanly(string fmt, string file, string expectedName)
    {
        string srcPath = Path.Combine(RepoRoot, "examples", "translators", file);
        var (blk, diags) = RegForge.Core.Translators.UtilityTranslators.Import(fmt, File.ReadAllText(srcPath), srcPath);
        Assert.DoesNotContain(diags, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal(expectedName, blk.Name);

        // Emit Cameo-Reg (.rfg), re-parse it, and run full RegForge pipeline!
        string rfg = RegForge.Core.Translators.UtilityTranslators.Export("cameo", blk);
        Assert.Contains($"block {expectedName}", rfg);
        if (fmt == "peakrdl") Assert.Contains("hardening = \"parity_even\"", rfg);
        if (fmt == "hdl-registers") Assert.Contains("enum ConfigBurstModeEnum", rfg);
        if (fmt == "opentitan")
        {
            Assert.Contains("@lock(name = \"CTRL_REGWEN\"", rfg);
            Assert.Contains("hardening = \"shadow\"", rfg);
        }
        var pipe = RegForgePipeline.RunFromSource(rfg, $"{expectedName}.rfg", EmitTargets.Verilog | EmitTargets.Cpp | EmitTargets.Formal);
        Assert.False(pipe.HasErrors, $"Translated {fmt} failed RegForge DRC:\n{string.Join('\n', pipe.Diagnostics)}\n\n{rfg}");

        // Mixed RO/W1C cannot be expressed in TOML. A pulse cannot be reduced
        // to plain OpenTitan WO without losing its one-cycle behavior.
        Assert.Contains("addrmap", RegForge.Core.Translators.UtilityTranslators.Export("peakrdl", pipe.Block));
        if (fmt == "peakrdl")
            Assert.Throws<InvalidDataException>(() => RegForge.Core.Translators.UtilityTranslators.Export("hdl-registers", pipe.Block));
        else
            Assert.Contains("mode =", RegForge.Core.Translators.UtilityTranslators.Export("hdl-registers", pipe.Block));
        if (fmt == "hdl-registers")
            Assert.Throws<InvalidDataException>(() => RegForge.Core.Translators.UtilityTranslators.Export("opentitan", pipe.Block));
        else
            Assert.Contains("registers:", RegForge.Core.Translators.UtilityTranslators.Export("opentitan", pipe.Block));
    }

    [Fact]
    public void Arbitrary24BitWidth_RegNumAutoPackAndPerFileTypeBanners_AllWorkCleanly()
    {
        // Exhaustively verify Hsiao (30, 24) SECDED math too!
        var code24 = HsiaoCode.Create(24);
        Assert.Equal(6, code24.CheckBits);
        ulong sample = 0xA5_C35AUL;
        uint cb = code24.EncodeCheckBits(sample);
        for (int b = 0; b < 30; b++)
        {
            ulong cd = b < 24 ? sample ^ (1UL << b) : sample;
            uint cc = b >= 24 ? cb ^ (1u << (b - 24)) : cb;
            var (dec, _, _, sbe, dbe) = code24.Decode(cd, cc);
            Assert.True(sbe && !dbe && dec == sample);
        }

        string path = Path.Combine(RepoRoot, "examples", "07_custom_24bit_adc.rfg");
        var res = RegForgePipeline.RunFromFile(path, EmitTargets.All);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
        Assert.Equal(24, res.Block.DataWidth);
        Assert.Equal(3, res.Block.ByteWidth);
        Assert.Equal(4UL, res.Block.AddrStride);

        // Verify reg_num & auto-assigned offsets + auto-bit-packing
        var ctrl = res.Block.Registers.First(r => r.Name == "ADC_CTRL");
        Assert.Equal(4UL, ctrl.Offset);
        Assert.Equal(1UL, ctrl.RegNum);
        Assert.Equal(0, ctrl.Fields.First(f => f.Name == "ENABLE").Lsb);
        Assert.Equal(1, ctrl.Fields.First(f => f.Name == "CONT").Lsb);
        var osr = ctrl.Fields.First(f => f.Name == "OSR");
        Assert.Equal(2, osr.Lsb); Assert.Equal(5, osr.Msb);
        var gain = ctrl.Fields.First(f => f.Name == "GAIN");
        Assert.Equal(6, gain.Lsb); Assert.Equal(8, gain.Msb);

        var calOff = res.Block.Registers.First(r => r.Name == "CAL_OFFSET_24");
        Assert.Equal(8UL, calOff.Offset);
        Assert.Equal(2UL, calOff.RegNum);

        // Verify per-file-type @banner headers & footers in native comment syntax!
        string sv = res.Files.First(f => f.RelativePath == "rtl/adc24_ctrl_regblock.sv").Content;
        Assert.Contains("// RTL Standard: IEEE 1800-2012", sv);
        Assert.Contains("// End of Synthesizable Verilog RTL", sv);

        string hpp = res.Files.First(f => f.RelativePath == "sw/cpp/adc24_ctrl_regs.hpp").Content;
        Assert.Contains("// MISRA-C++:2023 Zero-Heap Embedded HAL", hpp);
        Assert.Contains("// End of C++20 Embedded HAL", hpp);
        Assert.Contains("kDataMask    = 0xFFFFFFU", hpp);

        string py = res.Files.First(f => f.RelativePath == "tb/test_adc24_ctrl_cocotb.py").Content;
        Assert.Contains("# Ground Support Equipment (GSE) Python Verification Script", py);

        string html = res.Files.First(f => f.RelativePath == "docs/adc24_ctrl_datasheet.html").Content;
        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains("Controlled Interface Control Document (ICD)", html);
        Assert.Contains("Controlled ICD Footer", html);

        string tex = res.Files.First(f => f.RelativePath == "docs/adc24_ctrl_datasheet.tex").Content;
        Assert.Contains("% Copyright (c) 2026 RegForge Aerospace Systems", tex);

        string json = res.Files.First(f => f.RelativePath == "config/adc24_ctrl.regmap.json").Content;
        Assert.Contains("\"_banner\"", json);
    }

    [Fact]
    public void MultiSyntaxErrorInput_NeverCrashesAndReportsAllErrorsAtOnce()
    {
        // Deliberately broken file with 6+ simultaneous syntax & semantic errors!
        string broken = """
@regblock(name = "broken_ip", data_width = 32, addr_width = 8, bus = "bogus_bus")
block broken_ip {
    @lock(name = "BAD_LOCK", offset = 0x00, mode = "bogus_mode")
    @reg(offset = 0x03, hardening = "bogus_hardening", lock = "MISSING_LOCK")
    reg BROKEN_A {
        field F1 [3:0] : bogus_access = 0
        not_a_field ???
        field F2 [5:2] : rw = 0
    }
    @reg(offset = 0x04)
    reg BROKEN_B {
        field OK [0] : rw = 0xFF
    }
    "unterminated string
}
""";
        var res = RegForgePipeline.RunFromSource(broken, "broken.rfg");
        Assert.True(res.HasErrors);
        // Must collect MULTIPLE errors in a single pass without crashing!
        int errCount = res.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error);
        Assert.True(errCount >= 6, $"Expected >= 6 collected errors in one pass, got {errCount}:\n{string.Join('\n', res.Diagnostics)}");
    }

    [Fact]
    public void IoHubAdaptersFifoMemAndEcosystemExporters_AllGenerateCleanly()
    {
        string logPath = Path.Combine(Path.GetTempPath(), $"regforge_log_{Guid.NewGuid():N}.ndjson");
        try
        {
            RegForge.Core.Diagnostics.RegForgeLog.Configure(RegForge.Core.Diagnostics.LogForgeLevel.Debug, consolePretty: false, ndjsonFilePath: logPath);
            string path = Path.Combine(RepoRoot, "examples", "08_bus_adapters_fifo_mem.rfg");
            var res = RegForgePipeline.RunFromFile(path, EmitTargets.All);
            Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
            Assert.True(res.Block.HasAnyFifo);
            Assert.True(res.Block.HasAnyMemWindow);

            var rels = res.Files.Select(f => f.RelativePath).ToHashSet();
            Assert.Contains("rtl/io_hub_axi_to_risc.sv", rels);
            Assert.Contains("rtl/io_hub_axi4_full.sv", rels);
            Assert.Contains("rtl/io_hub_tlul.sv", rels);
            Assert.Contains("rtl/vhdl/io_hub_regblock.vhd", rels);
            Assert.Contains("rtl/io_hub_wishbone.sv", rels);
            Assert.Contains("rtl/io_hub_spi_slave.sv", rels);
            Assert.Contains("rtl/io_hub_ext_chip_adapter.sv", rels);
            Assert.Contains("docs/io_hub.svd", rels);
            Assert.Contains("uvm/io_hub_uvm_ral.sv", rels);
            Assert.Contains("sw/rust/io_hub_regs.rs", rels);
            Assert.Contains(res.Block.Registers, r => r.Name == "AES_KEY_128_W0" && r.WideTotalBits == 128);
            Assert.Contains(res.Block.Registers, r => r.Name == "AES_KEY_128_W3");
            Assert.Contains(res.Block.Registers, r => r.Name == "HUB_CTRL_ALIAS" && r.AliasOf == "HUB_CTRL");
            Assert.Contains(res.Block.Registers, r => r.Name == "PKT_COUNTER" && r.Kind == RegisterKind.Counter);
        }
        finally
        {
            RegForge.Core.Diagnostics.RegForgeLog.Shutdown();
        }

        string ndjson = File.ReadAllText(logPath);
        Assert.Contains("\"logger\":\"RegForge\"", ndjson);
        Assert.Contains("\"stage\":\"pipeline\"", ndjson);
        var events = File.ReadLines(logPath).Select(line => System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(line)).ToList();
        Assert.All(events, item => Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("message").GetString())));
        Assert.Single(events.Select(item => item.GetProperty("runId").GetString()).Distinct());
        Assert.Contains(events, item => item.GetProperty("stage").GetString() == "generation" &&
            item.GetProperty("fields").GetProperty("files").GetInt32() > 0);
        File.Delete(logPath);
    }

    [Fact]
    public void InlineHdlAnnotations_SvAndVhdl_AndAdvancedSystemRdl_AllImportCleanly()
    {
        string svInline = """
            // @regforge_block name="inline_pwm" data_width=32
            logic [31:0] ctrl;   // @regforge RW hardening=tmr desc="PWM control"
            logic [31:0] status; // @regforge RO desc="PWM status"
            """;
        var (svBlk, svDiags) = SpecImporters.ParseHdlAnnotations(svInline, "inline_pwm.sv");
        Assert.Empty(svDiags);
        Assert.Equal("inline_pwm", svBlk.Name);
        Assert.Equal(2, svBlk.Registers.Count);
        Assert.Equal(HardeningKind.Tmr, svBlk.Registers[0].Hardening);

        string vhdInline = """
            -- @regforge_block name="vhd_sensor" data_width=32
            signal cfg  : std_logic_vector(31 downto 0); -- @regforge RW hardening=parity_even desc="Sensor cfg"
            signal stat : std_logic_vector(31 downto 0); -- @regforge RO desc="Sensor stat"
            """;
        var (vhdBlk, vhdDiags) = SpecImporters.ParseHdlAnnotations(vhdInline, "vhd_sensor.vhd");
        Assert.Empty(vhdDiags);
        Assert.Equal("vhd_sensor", vhdBlk.Name);
        Assert.Equal(2, vhdBlk.Registers.Count);

        string advRdl = """
            addrmap adv_rdl {
                enum Mode { OFF = 0; ON = 1; };
                regfile {
                    reg { field { sw=rw; encode=Mode; } EN[0:0] = 0; } CTRL @ 0x00;
                } CH @ 0x00;
                reg { counter; field { sw=rw; } VAL[31:0] = 0; } EVENTS[2] @ 0x10 += 0x04;
            };
            """;
        var (rdlBlk, rdlDiags) = SpecImporters.ParseSystemRdl(advRdl, "adv.rdl");
        Assert.Empty(rdlDiags);
        Assert.Contains(rdlBlk.Enums, e => e.Name == "Mode");
        Assert.Contains(rdlBlk.Registers, r => r.Name == "CH_CTRL");
        Assert.Contains(rdlBlk.Registers, r => r.Name == "EVENTS_0" && r.Kind == RegisterKind.Counter);
        Assert.Contains(rdlBlk.Registers, r => r.Name == "EVENTS_1" && r.Offset == 0x14);
    }
}
