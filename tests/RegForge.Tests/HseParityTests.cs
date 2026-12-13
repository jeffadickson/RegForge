using CsCheck;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>RF-HSE-PARITY. Use the same checked-in fixtures as runtime/python/tests.</summary>
public sealed class HseParityTests
{
    private static string PathFor(string name) => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../..", "examples", "output", name, "config", name + ".regmap.json"));

    private static RegMapManifest Map(string name = "spacecraft_ctrl") => RegMapManifest.LoadFromFile(PathFor(name));

    private static RegForgeClient Device(string name = "spacecraft_ctrl")
    {
        var map = Map(name);
        return new RegForgeClient(map, new InMemorySimTransport(map));
    }

    [Fact]
    public void PingMatchesSchemaAndWordSize()
    {
        using var dev = Device();
        var ping = dev.Ping();
        Assert.True(ping.SchemaMatchesManifest);
        Assert.Equal(dev.Manifest.SchemaHash, ping.SchemaHash);
        Assert.Equal(4, ping.DataBytes);
    }

    [Fact]
    public void LockSequenceAutoRelocks()
    {
        using var dev = Device();
        Assert.Throws<InvalidOperationException>(() => dev.WriteRegister("FLIGHT_CTRL", 0x2005));
        dev.WriteRegister("FLIGHT_CTRL", 0x2005, autoUnlock: true);
        Assert.Equal(0x2005UL, dev.ReadRegister("FLIGHT_CTRL"));
        Assert.Equal(2UL, dev.ReadField("FLIGHT_CTRL", "MODE"));
        Assert.Throws<InvalidOperationException>(() => dev.WriteRegister("FLIGHT_CTRL", 1));
    }

    [Fact]
    public void AtomicFieldPreservesNeighbors()
    {
        using var dev = Device();
        Assert.Equal(0x530UL, dev.ReadRegister("GPIO_ATOMIC"));
        dev.WriteField("GPIO_ATOMIC", "HEATERS", 12);
        Assert.Equal(12UL, dev.ReadField("GPIO_ATOMIC", "HEATERS"));
        Assert.Equal(3UL, dev.ReadField("GPIO_ATOMIC", "PWR_RAILS"));
        Assert.Equal(5UL, dev.ReadField("GPIO_ATOMIC", "LEDS"));
    }

    [Fact]
    public void ShadowWriteAndIncrementingBurst()
    {
        var map = Map();
        var shadow = map.Registers.First(r => r.Hardening == "shadow");
        using var dev = new RegForgeClient(map, new InMemorySimTransport(map));
        dev.WriteRegister(shadow.Name, 0x1CAFE);
        Assert.Equal(0x1CAFEUL, dev.ReadRegister(shadow.Name));
        Assert.Equal(Enumerable.Repeat(0xFE000100UL, 4), dev.BurstRead(0x40, 4));
    }

    [Fact]
    public void BadCrcReturnsProtocolStatus()
    {
        using var sim = new InMemorySimTransport(Map());
        var frame = RfgpProtocol.EncodeFrame(5, RfgpCommand.Ping, []);
        frame[^1] ^= 255;
        var response = RfgpProtocol.DecodeFrame(sim.ExchangeFrame(frame));
        Assert.Equal(5, response.Seq);
        Assert.Equal((byte)RfgpStatus.ErrCrc, Assert.Single(response.Payload));
    }

    [Fact]
    public void MailboxGroupCommitsAllWords()
    {
        using var dev = Device();
        var packet = new Dictionary<string, ulong>
        {
            ["RF_PKT_HDR"] = 0x401, ["RF_PKT_DATA"] = 0xCAFEBABE, ["RF_PKT_COMMIT"] = 7
        };
        dev.SendMailboxGroup("RF_PACKET", packet);
        foreach (var (name, value) in packet) Assert.Equal(value, dev.ReadRegister(name));
    }

    [Fact]
    public void RetryCountsAttemptsWhileMetricsCountLogicalRequests()
    {
        var map = Map();
        int logs = 0;
        var fault = new FaultInjectTransport(new InMemorySimTransport(map), 2);
        var retry = new RetryTransport(new LoggingTransport(fault, (_, _, _) => logs++), 4);
        var metrics = new MetricsTransport(retry);
        using var dev = new RegForgeClient(map, metrics);
        Assert.True(dev.Ping().SchemaMatchesManifest);
        Assert.Equal(2, fault.InjectedFaults);
        Assert.Equal(2, retry.RetryCount);
        Assert.Equal(3, logs);
        Assert.Equal(1, metrics.FrameCount);
        var snapshot = dev.DumpAll();
        dev.TriggerEccScrub();
        Assert.Empty(dev.DiffAgainstSnapshot(snapshot));
    }

    [Fact]
    public void MissionConsoleRecoversAndCompletes()
    {
        var result = Examples.MissionConsole.Run(Map("startracker_g4"));
        Assert.Equal(2, result.Retries);
        Assert.True(result.Frames > 5);
    }

    [Fact]
    public void PhysicalUnitsClampSignedAndUnsignedRangesAndInterpolate()
    {
        using var dev = Device("phased_array_dsp");
        var bias = dev.Manifest.GetRegister("DAC_CTRL").GetField("VBIAS");
        Assert.Equal(1.65, bias.ConvertUnit(1650, "mV", "V"), 12);
        Assert.Throws<ArgumentException>(() => bias.ConvertUnit(1, "A", "V"));
        dev.WriteFieldPhysical("DAC_CTRL", "VBIAS", 1650, "mV");
        Assert.Equal(1.65, dev.ReadFieldPhysical("DAC_CTRL", "VBIAS", "V"), 0.002);
        Assert.Equal(1650, dev.ReadFieldPhysical("DAC_CTRL", "VBIAS", "mV"), 2.0);
        Assert.Throws<ArgumentException>(() => dev.WriteFieldPhysical("DAC_CTRL", "VBIAS", 1, "A"));
        dev.WriteFieldPhysical("DAC_CTRL", "VBIAS", 99, "V");
        Assert.Equal(0xFFFUL, dev.ReadField("DAC_CTRL", "VBIAS"));
        dev.WriteFieldPhysical("DAC_CTRL", "VSTEER", -5, "V");
        Assert.Equal(-5, dev.ReadFieldPhysical("DAC_CTRL", "VSTEER", "V"), 0.01);
        dev.WriteFieldPhysical("DAC_CTRL", "VSTEER", -99, "V");
        Assert.Equal(0x8000UL, dev.ReadField("DAC_CTRL", "VSTEER"));
        dev.WriteField("TEMP_SNS", "PA_TEMP", 1536);
        Assert.Equal(12.5, dev.ReadFieldPhysical("TEMP_SNS", "PA_TEMP", "C"), 0.1);
        dev.WriteFieldPhysical("TEMP_SNS", "PA_TEMP", 75, "C");
        Assert.Equal(75, dev.ReadFieldPhysical("TEMP_SNS", "PA_TEMP", "C"), 0.2);
    }

    [Fact]
    public void FragmentedRepliesSurviveArbitraryChunkSizes()
    {
        Gen.Int[1, 128].Sample(chunk =>
        {
            var reply = RfgpProtocol.EncodeFrame(11, RfgpCommand.BurstRead, new byte[513], true);
            using var input = new MemoryStream(reply);
            Assert.Equal(reply, RfgpWire.Exchange([1], 1000, (_, _, _) => { },
                (b, i, n) => input.Read(b, i, Math.Min(n, chunk)), _ => { }, _ => { }));
        }, iter: 128, threads: 1);
    }

    [Theory]
    [InlineData(1, 1, true, 9)]
    [InlineData(1, 7, false, 9)]
    [InlineData(1, 7, true, 8)]
    [InlineData(2, 7, true, 9)]
    public void RejectWrongOrShortReplies(byte seq, byte command, bool response, int length)
    {
        using var dev = new RegForgeClient(Map(), new Reply(RfgpProtocol.EncodeFrame(seq,
            (RfgpCommand)command, new byte[length], response)));
        Assert.Throws<InvalidDataException>(() => dev.ReadHealth());
    }

    private sealed class Reply(byte[] bytes) : IRfgpTransport
    {
        public int LastTimeout { get; private set; }

        public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
        {
            LastTimeout = timeoutMs;
            return bytes;
        }
        public void Dispose() { }
    }

    [Fact]
    public void TimeoutReachesTransportAndOversizedAddressesNeverWrap()
    {
        var reply = new Reply(RfgpProtocol.EncodeFrame(1, RfgpCommand.Health, new byte[9], true));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegForgeClient(Map(), reply, 0));
        using var dev = new RegForgeClient(Map(), reply, 2500);
        const ulong outside = 1UL << 32;
        Assert.Throws<OverflowException>(() => dev.ReadRaw(outside));
        Assert.Throws<OverflowException>(() => dev.WriteRaw(outside, 1));
        Assert.Throws<OverflowException>(() => dev.RmwRaw(outside, 1, 1));
        Assert.Throws<OverflowException>(() => dev.BurstRead(outside, 2));
        Assert.Equal(0, reply.LastTimeout);
        Assert.True(dev.ReadHealth().IsHealthy);
        Assert.Equal(2500, reply.LastTimeout);
    }

    [Fact]
    public async Task TcpBridgePreservesRequestAndSynchronizesOnOverlappingMarker()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        using var link = new TcpRfgpTransport("127.0.0.1", ((System.Net.IPEndPoint)listener.LocalEndpoint).Port);
        using var peer = await listener.AcceptTcpClientAsync();
        var map = Map();
        using var dev = new RegForgeClient(map, link);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        // Prequeue the known reply so a blocked synchronous read cannot starve the
        // server continuation on a loaded test runner. Verify the sent bytes separately.
        byte[] expected = RfgpProtocol.EncodeFrame(1, RfgpCommand.Ping, []);
        using var sim = new InMemorySimTransport(map);
        peer.GetStream().Write([0xA5, .. sim.ExchangeFrame(expected)]);
        Assert.True(dev.Ping().SchemaMatchesManifest);
        byte[] request = new byte[expected.Length];
        await peer.GetStream().ReadExactlyAsync(request, timeout.Token);
        Assert.Equal(expected, request);
    }

    [Theory]
    [InlineData("--serial")]
    [InlineData("--serial --ping")]
    [InlineData("--serial unused --sim")]
    [InlineData("--tcp localhost:0")]
    [InlineData("--baud 9600")]
    [InlineData("--serial unused --baud 0")]
    [InlineData("--serial unused --baud 2147483648")]
    [InlineData("--serial unused --baud 9600 --baud 4800")]
    [InlineData("--unknown")]
    public void RejectMalformedOptions(string options) =>
        Assert.Equal(1, Cli.Program.Main(["hse", PathFor("spacecraft_ctrl"), .. options.Split(' ')]));
}
