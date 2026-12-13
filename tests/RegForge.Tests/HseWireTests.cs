using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Exercise the framing code on arbitrary stream boundaries without opening hardware.</summary>
public sealed class HseWireTests
{
    private static byte[] Exchange(Func<byte[], int, int, int> read, int timeout = 1000)
    {
        int writes = 0, budget = 0, writeBudget = 0;
        var result = RfgpWire.Exchange([1, 2, 3], timeout, (b, i, n) =>
        {
            Assert.Equal(timeout, writeBudget);
            Assert.Equal(new byte[] { 1, 2, 3 }, b[i..(i + n)]);
            Assert.Equal(1, ++writes);
        }, read, ms => writeBudget = ms, ms => budget = ms);
        Assert.Equal(1, writes);
        Assert.InRange(budget, 1, timeout);
        return result;
    }

    [Fact]
    public void FragmentationPreservesOneFrameAndLeavesTheNextUnread()
    {
        var random = new Random(47131);
        foreach (int size in new[] { 0, 1, 255, 256, 65535 }.Concat(Enumerable.Range(0, 128).Select(_ => random.Next(4096))))
        {
            byte[] payload = new byte[size];
            random.NextBytes(payload);
            var expected = RfgpProtocol.EncodeFrame(9, RfgpCommand.BurstRead, payload, true);
            using var stream = new MemoryStream([0x5A, 0xA5, 0, 0xA5, .. expected, 0x42]);
            Assert.Equal(expected, Exchange((b, i, n) => stream.Read(b, i, Math.Min(random.Next(1, 32), n))));
            Assert.Equal(0x42, stream.ReadByte());
        }
    }

    [Fact]
    public void EveryTruncatedPrefixFailsIncludingAnInflatedLength()
    {
        byte[] frame = [0xA5, 0x5A, 0x81, 1, 1, 1, 0, 0, 0, 0];
        for (int i = 0; i <= frame.Length; i++)
        {
            if (i == frame.Length) frame[6] = 255;
            using var stream = new MemoryStream(frame[..i]);
            var error = Assert.Throws<EndOfStreamException>(() => Exchange(stream.Read));
            Assert.Contains("Incomplete RFGP", error.Message);
        }
    }

    [Fact]
    public void NoiseCannotRenewTheTimeout()
    {
        int calls = 0;
        var error = Assert.Throws<TimeoutException>(() => Exchange((b, i, n) =>
        {
            if (++calls > 3) throw new InvalidOperationException("Budget renewed");
            Thread.Sleep(25);
            b[i] = 0;
            return 1;
        }, 10));
        Assert.Contains("RFGP", error.Message);
    }

    [Fact]
    public void InvalidArgumentsFailBeforeIo()
    {
        Assert.Throws<ArgumentException>("portName", () => new SerialRfgpTransport(" ", 0));
        Assert.Throws<ArgumentOutOfRangeException>("baudRate", () => new SerialRfgpTransport("unused", 0));
        Assert.Throws<ArgumentNullException>("request", () => RfgpWire.Exchange(null!, 10,
            (_, _, _) => throw new InvalidOperationException(), (_, _, _) => 0, _ => { }, _ => { }));
        foreach (int timeout in new[] { -1, 0 })
            Assert.Throws<ArgumentOutOfRangeException>(() => Exchange((_, _, _) => 0, timeout));
    }
}
