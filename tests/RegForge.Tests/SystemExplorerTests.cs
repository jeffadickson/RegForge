using System.Text.Json;
using System.Text.Json.Nodes;
using RegForge.Cameo;
using RegForge.Core.Analysis;
using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Publish a real hierarchy and open independent simulated sessions for headless commands.</summary>
public sealed class ExplorerFixture : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("rf-explorer-");
    public string PathToIndex { get; }

    public ExplorerFixture()
    {
        var source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../examples/hierarchy/explorer.soc.rfg"));
        var result = SocProject.Build(source, 1);
        Assert.True(result.Audit?.Passed, string.Join(" ", result.Diagnostics));
        result.Publish(_folder.FullName);
        PathToIndex = Path.Combine(_folder.FullName, result.Files.Single(f => f.Category == "hse-index").RelativePath);
    }

    public void Dispose() => _folder.Delete(recursive: true);
}

/// <summary>Exercise the WinForms command boundary without starting the desktop or requiring a port.</summary>
public sealed class SystemExplorerTests(ExplorerFixture fixture) : IClassFixture<ExplorerFixture>
{
    private sealed class Link(RegMapManifest manifest) : IRfgpTransport
    {
        private readonly InMemorySimTransport _model = new(manifest);
        internal List<(RfgpCommand Command, uint Address)> Frames { get; } = [];
        internal uint? FailWrite { get; set; }
        internal bool LoseWrite { get; set; }
        internal bool FailRead { get; set; }
        internal bool Closed { get; private set; }

        public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
        {
            var request = RfgpProtocol.DecodeFrame(txFrame);
            if (request.Command == RfgpCommand.Ping) return _model.ExchangeFrame(txFrame, timeoutMs);
            uint address = BitConverter.ToUInt32(request.Payload);
            Frames.Add((request.Command, address));
            if (request.Command == RfgpCommand.ReadReg && FailRead) throw new IOException("sample failed");
            if (request.Command == RfgpCommand.WriteReg)
            {
                if (FailWrite == address) throw new IOException("write interrupted");
                if (LoseWrite) return RfgpProtocol.EncodeFrame(request.Seq, request.Command, [0], isResponse: true);
            }
            return _model.ExchangeFrame(txFrame, timeoutMs);
        }

        public void Dispose() { Closed = true; _model.Dispose(); }
    }

    private (SystemExplorer Explorer, Link Channels) Open(int limit = 16)
    {
        Link? ch = null;
        var client = SocClient.Open(fixture.PathToIndex, endpoint =>
        {
            var transport = new Link(endpoint.Manifest);
            if (endpoint.Path == "CH") ch = transport;
            return transport;
        });
        return (new SystemExplorer(client, limit), ch!);
    }

    [Fact]
    public async Task PreviewChangesOnlyTheSelectedInstance()
    {
        await using var session = await SystemExplorer.OpenAsync(fixture.PathToIndex);
        var edit = await session.ExecuteAsync(ExplorerOperation.Compare, new("EAST.ADC1.CONTROL.GAIN", Raw: 3));
        Assert.True(edit.Success, edit.Error?.Message);
        Assert.Equal(new ExplorerChange("EAST.ADC1.CONTROL", 0x50, 0x30, 0xf1), Assert.Single(edit.Changes!));
        var applied = await session.ExecuteAsync(ExplorerOperation.Restore,
            new(Configuration: edit.Configuration, Receipt: edit.Receipt));
        Assert.True(applied.Success, applied.Error?.Message);
        Assert.Equal(1, applied.Completed);
        foreach (var side in new[] { "WEST", "EAST" })
            await session.ExecuteAsync(ExplorerOperation.Watch, new(side + ".ADC1.CONTROL.GAIN", true));
        var samples = (await session.ExecuteAsync(ExplorerOperation.Sample)).Samples!;
        Assert.Equal(5UL, samples.Single(s => s.Path.StartsWith("WEST.")).Raw);
        Assert.Equal(3UL, samples.Single(s => s.Path.StartsWith("EAST.")).Raw);
        foreach (var path in new[] { "EAST.ADC1.CONTROL.GAIN", "CH.STREAM.DATA", "IP.PROTECTED.LIMIT" })
            Assert.False((await session.ExecuteAsync(ExplorerOperation.Compare, new(path, Raw: 16))).Success);
    }

    private static string Edit(string source, string path, ulong value)
    {
        var node = JsonNode.Parse(source)!;
        node["entries"]!.AsArray().Single(entry => entry!["path"]!.GetValue<string>() == path)!["value"] = $"0x{value:X16}";
        return node.ToJsonString();
    }

    [Fact]
    public async Task AutomationSmokeMapsWordsWatchesAndRoundTripsAConfiguration()
    {
        await using var session = await SystemExplorer.OpenAsync(fixture.PathToIndex);
        var map = (await session.ExecuteAsync(ExplorerOperation.Map)).Map!;
        var level = map.Single(w => w.Path == "CH.DRIVE");
        Assert.Contains(session.Reservations, r => r.Path == "EAST.GAP" && r.Address == 0x80002400UL && r.Size == 1024);
        Assert.Contains(map, w => w.Group == "Commit UPDATE");
        Assert.Contains(map, w => w.Group == "Snapshot FREEZE");
        Assert.Equal(0x80000000UL, level.Address);
        Assert.Equal(0xffUL, level.RestoreMask);
        Assert.Equal(7, Assert.Single(level.Fields).High);
        Assert.Contains(map, w => w.Endpoint == "IP" && w.Address >= 0x80000100);
        Assert.Contains(map, w => w.Path == "CH.TABLE" && w.Depth == 4 && w.Stride == 4);
        var adc = map.Single(w => w.Path == "EAST.ADC1.CONTROL");
        Assert.Equal(0x80002800UL, adc.Address);
        Assert.Equal(0xF1UL, adc.RestoreMask);
        Assert.Equal(adc, Assert.Single((await session.ExecuteAsync(ExplorerOperation.Map, new("east.adc1.control.gain"))).Map!));
        Assert.Equal(0x50UL, adc.Reset);
        Assert.Equal(new[] { "GAIN", "ENABLE" }, adc.Fields.Select(f => f.Name));
        Assert.Equal(0UL, map.Single(w => w.Path == "IP.PROTECTED").RestoreMask);
        Assert.Single((await session.ExecuteAsync(ExplorerOperation.Map, new("ch.drive"))).Map!);
        var watched = await session.ExecuteAsync(ExplorerOperation.Watch, new("ch.drive.level", true));
        Assert.Equal("CH.DRIVE.LEVEL", Assert.Single(watched.Watches!));
        string original = (await session.ExecuteAsync(ExplorerOperation.Capture)).Configuration!;
        var desired = Edit(original, "CH.DRIVE", 3);
        var compare = await session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: desired));
        Assert.Equal(new ExplorerChange("CH.DRIVE", 0, 3, 255), Assert.Single(compare.Changes!));
        var restore = await session.ExecuteAsync(ExplorerOperation.Restore, new(Configuration: desired, Receipt: compare.Receipt));
        Assert.True(restore.Success, restore.Error?.Message);
        Assert.Equal(1, restore.Completed);
        var sample = Assert.Single((await session.ExecuteAsync(ExplorerOperation.Sample)).Samples!);
        Assert.Equal(3UL, sample.Raw);
        Assert.Equal(1.5, sample.Physical);
        Assert.Equal("V", sample.Units);
        Assert.Contains("CH.DRIVE.LEVEL", JsonSerializer.Serialize(sample));
        var stale = await session.ExecuteAsync(ExplorerOperation.Restore, new(Configuration: desired, Receipt: compare.Receipt));
        Assert.Equal("stale", stale.Error?.Code);
        var reverse = await session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: original));
        Assert.True((await session.ExecuteAsync(ExplorerOperation.Restore, new(Configuration: original, Receipt: reverse.Receipt))).Success);
        Assert.Equal(original, (await session.ExecuteAsync(ExplorerOperation.Capture)).Configuration);
    }

    [Fact]
    public async Task PollOncePerWordBoundHistoryAndNeverTreatFaultsAsZero()
    {
        var (view, link) = Open(3);
        await using var session = view;
        foreach (string path in new[] { "CH.MIRROR", "CH.STREAM", "CH.TABLE", "CH.PERIOD_W0", "CH.TIMEBASE_W0", "IP.STATUS.MODE", "missing" })
            Assert.False((await session.ExecuteAsync(ExplorerOperation.Watch, new(path, true))).Success);
        Assert.Empty(link.Frames);
        await session.ExecuteAsync(ExplorerOperation.Watch, new("CH.DRIVE.LEVEL", true));
        await session.ExecuteAsync(ExplorerOperation.Watch, new("CH.DRIVE", true));
        var first = await session.ExecuteAsync(ExplorerOperation.Sample);
        Assert.Equal(2, first.Samples!.Count);
        Assert.Equal((RfgpCommand.ReadReg, 0U), Assert.Single(link.Frames));
        link.FailRead = true;
        var second = await session.ExecuteAsync(ExplorerOperation.Sample);
        Assert.False(second.Success);
        Assert.All(second.Samples!, value => { Assert.Null(value.Raw); Assert.NotNull(value.Error); });
        var history = await session.ExecuteAsync(ExplorerOperation.History);
        Assert.Equal(new long[] { 1, 2, 2 }, history.Samples!.Select(v => v.Cycle));
        Assert.Equal(2, (await session.ExecuteAsync(ExplorerOperation.History, new("ch.drive.level"))).Samples!.Count);
        await session.ExecuteAsync(ExplorerOperation.Watch, new("CH.DRIVE", false));
        Assert.Single((await session.ExecuteAsync(ExplorerOperation.Watch)).Watches!);
    }

    [Fact]
    public async Task ForeignMalformedAndReservedImagesAreRejectedBeforeIo()
    {
        var (view, link) = Open();
        await using var session = view;
        var original = (await session.ExecuteAsync(ExplorerOperation.Capture)).Configuration!;
        var changed = Edit(original, "CH.DRIVE", 17);
        link.Frames.Clear();
        var diff = await session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: changed, Against: original));
        Assert.True(diff.Success);
        Assert.Null(diff.Receipt);
        Assert.Equal(17UL, Assert.Single(diff.Changes!).After);
        var rng = new Random(7782);
        for (int bit = 8; bit < 64; bit++)
        {
            var bad = Edit(original, "CH.DRIVE", (1UL << bit) | (uint)rng.Next(256));
            var reply = await session.ExecuteAsync(ExplorerOperation.Restore, new(Configuration: bad, Receipt: "forged"));
            Assert.Equal("image", reply.Error?.Code);
        }
        foreach (string bad in new[] { "{}", "{", "null", original.Replace("CH.DRIVE", "CH.CONFIG"),
            original.Replace("\"identity\": \"", "\"identity\": \"bad"), original.Replace("\"version\": 1", "\"version\": 1,\"version\": 1") })
        {
            var reply = await session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: bad));
            Assert.False(reply.Success);
        }
        Assert.Empty(link.Frames);
    }

    [Fact]
    public async Task InterruptedWritesAndWrongReadbackAreExplicitlyReported()
    {
        var (view, link) = Open();
        await using var session = view;
        var original = (await session.ExecuteAsync(ExplorerOperation.Capture)).Configuration!;
        string desired = Edit(Edit(original, "CH.DRIVE", 13), "CH.CONFIG", 1);
        var preview = await session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: desired));
        link.FailWrite = 4;
        var partial = await session.ExecuteAsync(ExplorerOperation.Restore, new(Configuration: desired, Receipt: preview.Receipt));
        Assert.False(partial.Success);
        Assert.Equal(1, partial.Completed);
        Assert.True(partial.Error!.Uncertain);
        Assert.Equal("CH.CONFIG", partial.Error.Path);
        link.FailWrite = null;
        link.LoseWrite = true;
        preview = await session.ExecuteAsync(ExplorerOperation.Compare, new(Configuration: desired));
        Assert.Equal("CH.CONFIG", Assert.Single(preview.Changes!).Path);
        var mismatch = await session.ExecuteAsync(ExplorerOperation.Restore, new(Configuration: desired, Receipt: preview.Receipt));
        Assert.Equal("readback", mismatch.Error?.Code);
        Assert.True(mismatch.Error!.Uncertain);
    }

    [Fact]
    public async Task CommandsSerializeAndCancellationDoesNotLeakAGateOrADevice()
    {
        var (session, link) = Open(32);
        await using (session)
        {
            await session.ExecuteAsync(ExplorerOperation.Watch, new("CH.DRIVE", true));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                session.ExecuteAsync(ExplorerOperation.Sample, token: new CancellationToken(true)));
            var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => session.ExecuteAsync(ExplorerOperation.Sample)));
            Assert.All(results, r => Assert.True(r.Success));
            var history = (await session.ExecuteAsync(ExplorerOperation.History)).Samples!;
            Assert.Equal(Enumerable.Range(1, 12).Select(i => (long)i), history.Select(s => s.Cycle));
        }
        Assert.True(link.Closed);
        Assert.Equal("closed", (await session.ExecuteAsync(ExplorerOperation.Capture)).Error?.Code);
        await Assert.ThrowsAsync<InvalidDataException>(() => SystemExplorer.OpenAsync(fixture.PathToIndex, new Dictionary<string, string>()));
    }
}
