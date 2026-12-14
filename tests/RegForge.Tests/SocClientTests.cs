using RegForge.Cameo;
using RegForge.Core.Analysis;
using RegForge.Core.Validation;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Exercise real index publication and RFGP frames. This spy validates ordering and offsets, not RTL behavior.</summary>
public sealed class SocClientTests
{
    private sealed class Spy(RegMapManifest manifest) : IRfgpTransport
    {
        private readonly InMemorySimTransport _sim = new(manifest);
        internal List<(RfgpCommand Op, uint Offset)> Traffic { get; } = [];
        internal int Fail { get; set; } = -1;
        internal bool FifoFault { get; set; }
        internal Action? OnRead { get; set; }
        internal RegForgeClient Direct => new(manifest, _sim);
        internal bool Closed { get; private set; }
        public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
        {
            var frame = RfgpProtocol.DecodeFrame(txFrame);
            if (frame.Command == RfgpCommand.Ping) return _sim.ExchangeFrame(txFrame, timeoutMs);
            uint address = BitConverter.ToUInt32(frame.Payload);
            Traffic.Add((frame.Command, address));
            if (frame.Command == RfgpCommand.ReadReg) OnRead?.Invoke();
            if (address == 12 && FifoFault)
                return RfgpProtocol.EncodeFrame(frame.Seq, frame.Command, [(byte)RfgpStatus.ErrBusFault], isResponse: true);
            if (Traffic.Count == Fail) throw new IOException("link interrupted");
            // These ports live outside the in-memory transport. Return a traceable address on reads.
            if (manifest.Name == "host_ports" && address is >= 12 and < 48)
            {
                byte[] payload = frame.Command == RfgpCommand.ReadReg ? [0, .. BitConverter.GetBytes(address)] : [0];
                return RfgpProtocol.EncodeFrame(frame.Seq, frame.Command, payload, isResponse: true);
            }
            return _sim.ExchangeFrame(txFrame, timeoutMs);
        }
        public void Dispose() { Closed = true; _sim.Dispose(); }
    }

    [Fact]
    public async Task RoutesUnitsSequencesWindowsAndFaults()
    {
        var source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../examples/hierarchy/host.soc.rfg"));
        var result = SocProject.Build(source, 1);
        Assert.True(result.Audit?.Passed, string.Join(" ", result.Diagnostics));
        var index = result.Files.Single(x => x.Category == "hse-index");
        var broken = index with { Content = index.Content.Replace("\"FifoBi\"", "\"FifoTx\"") };
        Assert.Throws<InvalidDataException>(() => BindingAudit.Verify(result.Files.Select(x => x == index ? broken : x).ToArray(),
            result.Instances, "RACK"));
        var folder = Directory.CreateTempSubdirectory("rf-hse-");
        try
        {
            result.Publish(folder.FullName);
            var path = Path.Combine(folder.FullName, index.RelativePath);
            var spies = new List<Spy>();
            using (var client = SocClient.Open(path, endpoint =>
            {
                var spy = new Spy(endpoint.Manifest);
                spies.Add(spy);
                return spy;
            }))
            {
                Assert.Equal(new[] { "CH", "IP" }, client.Endpoints.Select(e => e.Path));
                var ch = spies[0];
                var ip = spies[1];
                var write = await client.WritePhysicalAsync("ch.drive.level", 1500, "mV");
                Assert.True(write.Success, write.Error?.Message);
                Assert.Equal(3UL, write.Value);
                Assert.Equal(1.5, (await client.ReadPhysicalAsync("CH.DRIVE.LEVEL", "V")).Value);
                Assert.Equal("invalid", (await client.ReadPhysicalAsync("CH.DRIVE.LEVEL", "A")).Error?.Code);
                Assert.Equal(254UL, (await client.WritePhysicalAsync("CH.CAL.TRIM", -0.75, "V")).Value);
                Assert.Equal(-1000d, (await client.ReadPhysicalAsync("CH.CAL.TRIM", "mV")).Value);
                Assert.Equal(6UL, (await client.WritePhysicalAsync("CH.CAL.CURVE", 3, "V")).Value);
                Assert.Equal(3d, (await client.ReadPhysicalAsync("CH.CAL.CURVE", "V")).Value);
                Assert.Equal(8UL, (await client.WritePhysicalAsync("CH.CAL.CURVE", 100, "V")).Value);
                Assert.Equal(254UL, (await client.ReadAsync("CH.CAL.TRIM")).Value);
                Assert.True((await client.ReadAsync("CH.MIRROR.RUN")).Success);
                Assert.Equal(8u, ch.Traffic[^1].Offset);
                Assert.True((await client.WriteAsync("IP.GUARDED.LEVEL", 3)).Success);
                Assert.True((await client.WriteAsync("IP.PROTECTED", 7)).Success);
                Assert.Equal(new uint[] { 8, 8, 8, 16, 16, 12 }, ip.Traffic.Select(t => t.Offset));
                Assert.False((await client.WriteAsync("IP.STATUS.MODE", 1)).Success);
                Assert.True((await client.PushAsync("CH.STREAM", 123)).Success);
                Assert.Equal(12UL, (await client.PopAsync("CH.STREAM")).Value);
                Assert.True((await client.WriteMemoryAsync("CH.TABLE", 3, 50)).Success);
                Assert.Equal(28UL, (await client.ReadMemoryAsync("CH.TABLE", 3)).Value);
                Assert.False((await client.ReadMemoryAsync("CH.TABLE", -1)).Success);
                Assert.False((await client.ReadMemoryAsync("CH.TABLE", 4)).Success);
                Assert.False((await client.WriteAsync("CH.PERIOD_W1", 4)).Success);
                Assert.False((await client.CommitAsync("CH.UPDATE", [1])).Success);
                Assert.True((await client.CommitAsync("CH.UPDATE", [7, 8])).Success);
                Assert.Equal(new ulong[] { 40, 44 }, (await client.SnapshotAsync("CH.FREEZE")).Value);
                Assert.Equal(new uint[] { 12, 12, 28, 28, 32, 36, 40, 44 }, ch.Traffic.TakeLast(8).Select(t => t.Offset));
                // Verify automatic relock and recovery following a broken key sequence.
                Assert.Throws<InvalidOperationException>(() => ip.Direct.WriteRaw(12, 4));
                ip.Fail = ip.Traffic.Count + 2;
                Assert.Equal("transport", (await client.WriteAsync("IP.PROTECTED", 5)).Error?.Code);
                Assert.Equal("device", (await client.WriteAsync("IP.PROTECTED", 5)).Error?.Code);
                Assert.True((await client.WriteAsync("IP.PROTECTED", 5)).Success);
                Assert.Equal(5UL, (await client.ReadAsync("IP.PROTECTED")).Value);
                int at = ch.Traffic.Count;
                ch.FifoFault = true;
                Assert.Equal("device", (await client.PushAsync("CH.STREAM", 1)).Error?.Code);
                Assert.Equal("device", (await client.PopAsync("CH.STREAM")).Error?.Code);
                Assert.Equal(at + 2, ch.Traffic.Count);
                ch.FifoFault = false;
                Assert.Equal(12UL, (await client.PopAsync("CH.STREAM")).Value);

                // Inject cancellation inside the synchronous exchange. The first response must
                // drain before the next step or caller, even when cancellation has been observed.
                using var interrupted = new CancellationTokenSource();
                ch.OnRead = interrupted.Cancel;
                var cancelled = await client.BatchAsync([new("CH.CONFIG"), new("CH.MIRROR")], interrupted.Token);
                Assert.Equal("cancelled", cancelled.Error?.Code);
                Assert.Equal(1, cancelled.Error!.Completed);
                Assert.False(cancelled.Error.Uncertain);
                ch.OnRead = null;
                using var finished = new CancellationTokenSource();
                var observed = await client.ReadAsync("CH.CAL.TRIM", finished.Token);
                finished.Cancel();
                Assert.True(observed.Success);
                Assert.Equal(254UL, observed.Value);
                int before = ch.Traffic.Count;
                Assert.False((await client.BatchAsync([new("CH.CONFIG.RUN", 1), new("CH.UNKNOWN")])).Success);
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    client.ReadAsync("CH.CONFIG", new CancellationToken(true)));
                Assert.Equal(before, ch.Traffic.Count);
                ch.Fail = before + 2;
                var batch = await client.BatchAsync([new("CH.CONFIG.RUN", 1), new("CH.CONFIG"), new("IP.STATUS")]);
                Assert.Equal("transport", batch.Error?.Code);
                Assert.Equal(1, batch.Error!.Completed);
                Assert.True(batch.Error.Uncertain);
                Assert.Equal("CH.CONFIG", batch.Error.Path);
                Assert.Equal(1UL, (await client.ReadAsync("CH.CONFIG.RUN")).Value);
            }
            Assert.All(spies, s => Assert.True(s.Closed));
            File.AppendAllText(Path.Combine(folder.FullName, "soc/modules/CH.regmap.json"), " ");
            Assert.Throws<InvalidDataException>(() => SocClient.Open(path, _ => throw new InvalidOperationException()));
        }
        finally { folder.Delete(true); }
    }
}
