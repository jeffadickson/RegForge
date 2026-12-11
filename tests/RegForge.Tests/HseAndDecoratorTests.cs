using System.Text;
using RegForge.Core;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>
/// Comprehensive unit tests for C# Ground Support Equipment (RegForge.Hse):
/// RFGP v1 CRC-16/framing/endianness, Transport Decorator chains (Retry, Metrics, Logging, FaultInject),
/// and the StarTracker-G4 end-to-end flight computer manifest.
/// </summary>
public sealed class HseAndDecoratorTests
{
    private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void RfgpProtocol_StandardCrc16VectorAndEndianWordPacking()
    {
        // Standard CRC-16/CCITT-FALSE check value for "123456789" is 0x29B1
        Assert.Equal((ushort)0x29B1, RfgpProtocol.ComputeCrc16(Encoding.ASCII.GetBytes("123456789")));

        // Verify LE & BE round-trip for 1, 2, 3 (24-bit!), 4, and 8 byte widths
        foreach (int bw in new[] { 1, 2, 3, 4, 8 })
        {
            ulong mask = bw == 8 ? ulong.MaxValue : (1UL << (bw * 8)) - 1UL;
            ulong sample = 0x0123_4567_89AB_CDEFUL & mask;
            var buf = new byte[bw];
            foreach (bool be in new[] { false, true })
            {
                RfgpProtocol.PackWord(sample, buf, bw, be);
                ulong unpacked = RfgpProtocol.UnpackWord(buf, bw, be);
                Assert.Equal(sample, unpacked);
            }
        }

        // Frame encode/decode round-trip + corruption rejection
        byte[] frame = RfgpProtocol.EncodeFrame(0x2A, RfgpCommand.ReadReg, [0x10, 0x00, 0x00, 0x00]);
        var dec = RfgpProtocol.DecodeFrame(frame);
        Assert.Equal((byte)0x2A, dec.Seq);
        Assert.Equal(RfgpCommand.ReadReg, dec.Command);
        Assert.Equal(new byte[] { 0x10, 0x00, 0x00, 0x00 }, dec.Payload);

        // Corrupt CRC -> throws InvalidDataException
        frame[^1] ^= 0x01;
        Assert.Throws<InvalidDataException>(() => RfgpProtocol.DecodeFrame(frame));
        // Short frame -> throws InvalidDataException
        Assert.Throws<InvalidDataException>(() => RfgpProtocol.DecodeFrame([0xA5, 0x5A]));
    }

    [Fact]
    public void TransportDecoratorChain_RecoversFromInjectedCrcFaultsAndTracksMetrics()
    {
        string spec = Path.Combine(RepoRoot, "examples", "09_startracker_flight_computer.rfg");
        var res = RegForgePipeline.RunFromFile(spec, EmitTargets.RegMapJson);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
        var manifest = RegMapManifest.LoadFromJson(res.Files.Single().Content);

        int loggedCount = 0;
        var sim = new InMemorySimTransport(manifest);
        var fault = new FaultInjectTransport(sim, corruptFirstNFrames: 2);
        var logger = new LoggingTransport(fault, (_, _, _) => loggedCount++);
        var retry = new RetryTransport(logger, maxRetries: 4);
        var metrics = new MetricsTransport(retry);
        using var client = new RegForgeClient(manifest, metrics);

        // PING automatically retries past 2 injected CRC corruptions!
        var ping = client.Ping();
        Assert.True(ping.SchemaMatchesManifest);
        Assert.Equal(2, fault.InjectedFaults);
        Assert.Equal(2, retry.RetryCount);
        Assert.Equal(1, metrics.FrameCount);
        Assert.Equal(3, loggedCount); // 2 failed + 1 succeeded

        // Exercise 3-byte ADCS_SAFE_LOCK ("STA"), atomic write-mask, shadow, and 96-bit mailbox!
        client.WriteField("POWER_SWITCHES", "CAM_PWR", 1);
        Assert.Equal(1UL, client.ReadField("POWER_SWITCHES", "CAM_PWR"));

        Assert.Throws<InvalidOperationException>(() => client.WriteRegister("ADCS_MODE_CTRL", 0x27, autoUnlock: false));
        client.WriteRegister("ADCS_MODE_CTRL", 0x27, autoUnlock: true);
        Assert.Equal(0x27UL, client.ReadRegister("ADCS_MODE_CTRL"));

        client.WriteRegister("THRUSTER_ARM", 0x0001_A55A);
        Assert.Equal(0x0001_A55AUL, client.ReadRegister("THRUSTER_ARM"));

        client.SendMailboxGroup("SLEW_TARGET", new Dictionary<string, ulong>
        {
            ["TARGET_RA"] = 101_287_155UL,
            ["TARGET_DEC"] = 16_716_116UL,
            ["TARGET_COMMIT"] = (7UL << 16) | 1200UL
        });
        Assert.Equal(101_287_155UL, client.ReadRegister("TARGET_RA"));
        Assert.True(metrics.TxBytes > 0 && metrics.RxBytes > 0);
    }

    [Fact]
    public void CppStaticAllocChecker_RejectsDynamicHeapAndPassesAllGeneratedAndDemoCpp()
    {
        string badCpp = """
            #include <vector>
            #include <unordered_map>
            void oops() {
                int* p = new int[4];
                void* q = malloc(16);
                delete[] p;
                free(q);
            }
            """;
        var badDiags = RegForge.Core.Validation.CppStaticAllocChecker.Verify(badCpp, "bad.cpp");
        Assert.Contains(badDiags, d => d.Code == "RF_CPP_HEAP_HDR" && d.Message.Contains("<vector>"));
        Assert.Contains(badDiags, d => d.Code == "RF_CPP_HEAP_HDR" && d.Message.Contains("<unordered_map>"));
        Assert.Contains(badDiags, d => d.Code == "RF_CPP_HEAP_OP" && d.Message.Contains("'new'"));
        Assert.Contains(badDiags, d => d.Code == "RF_CPP_HEAP_OP" && d.Message.Contains("'malloc'"));

        // Verify both embedded C++20 test & StarTracker-G4 flight software are 100% static allocation!
        foreach (string cppFile in new[]
        {
            Path.Combine(RepoRoot, "tests", "cpp_verify", "test_spacecraft_regs.cpp"),
            Path.Combine(RepoRoot, "examples", "startracker_e2e_demo", "flight_software.cpp")
        })
        {
            var diags = RegForge.Core.Validation.CppStaticAllocChecker.Verify(File.ReadAllText(cppFile), cppFile);
            Assert.Empty(diags);
        }

        // Verify generated StarTracker-G4 C++20 header + all 6 HDL targets (SV, VHDL-2008, Chisel, SpinalHDL, Amaranth, Clash)
        string spec = Path.Combine(RepoRoot, "examples", "09_startracker_flight_computer.rfg");
        var res = RegForgePipeline.RunFromFile(
            spec,
            EmitTargets.Verilog | EmitTargets.Vhdl | EmitTargets.Chisel | EmitTargets.SpinalHdl | EmitTargets.Amaranth | EmitTargets.Clash | EmitTargets.Cpp);
        Assert.False(res.HasErrors, string.Join('\n', res.Diagnostics));
        var rels = res.Files.Select(f => f.RelativePath).ToHashSet();
        Assert.Contains("rtl/startracker_g4_regblock.sv", rels);
        Assert.Contains("rtl/vhdl/startracker_g4_regblock.vhd", rels);
        Assert.Contains("rtl/chisel/startracker_g4_chisel.scala", rels);
        Assert.Contains("rtl/spinalhdl/startracker_g4_spinal.scala", rels);
        Assert.Contains("rtl/amaranth/startracker_g4_amaranth.py", rels);
        Assert.Contains("rtl/clash/StartrackerG4RegBlock.hs", rels);
        Assert.Contains("sw/cpp/startracker_g4_regs.hpp", rels);
    }
}
