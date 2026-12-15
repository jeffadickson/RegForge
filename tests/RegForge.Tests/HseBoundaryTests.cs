using RegForge.Hse;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check RFGP command lengths independently of the envelope length and CRC.</summary>
public sealed class HseBoundaryTests
{
    private static RegMapManifest Map() => RegMapManifest.LoadFromJson("""
        {"name":"lanes","data_width":24,"byte_width":3,"endian":"big","bus_endian":"little",
         "registers":[{"name":"DATA","offset":0,"width":24,"reset_value":1193046,
           "fields":[{"name":"VALUE","lsb":0,"msb":23,"width":24,"mask":16777215,"access":"rw"}]}]}
        """);

    [Fact]
    public void PingReportsAllThreeIndependentLaneFlags()
    {
        for (byte flags = 0; flags < 8; flags++)
        {
            var map = Map();
            map.Endian = (flags & 1) == 0 ? "little" : "big";
            map.BusEndian = (flags & 2) == 0 ? "little" : "big";
            map.BitOrder = (flags & 4) == 0 ? "lsb0" : "msb0";
            using var device = new RegForgeClient(map, new InMemorySimTransport(map));
            Assert.Equal(flags, device.Ping().Flags);
        }
    }

    [Fact]
    public void UpperHalfWriteRequiresBothCorrespondingStrobes()
    {
        // Keep the two halves observably different. A missing mask strobe must
        // preserve both ordinary RW data and sticky W1C events.
        var map = RegMapManifest.LoadFromJson("""
            {"name":"events","endian":"big","bus_endian":"little",
             "registers":[{"name":"DATA","offset":0,"write_mask":"upperhalf","reset_value":65535,
               "fields":[{"name":"DATA","lsb":0,"msb":7,"width":8,"mask":255},
                         {"name":"EVENTS","lsb":8,"msb":15,"width":8,"mask":65280,"access":"w1c"}]}]}
            """);
        for (byte strobe = 0; strobe < 16; strobe++)
        {
            using var device = new RegForgeClient(map, new InMemorySimTransport(map));
            device.WriteRaw(0, 0xC35AFF00, strobe);
            ulong low = (strobe & 5) == 5 ? 0xA5UL : 0xFFUL;
            ulong high = (strobe & 10) == 10 ? 0x3CUL : 0xFFUL;
            Assert.Equal((high << 8) | low, device.ReadRaw(0));
        }
    }

    [Theory]
    [InlineData(0x81)]
    [InlineData(0x02)]
    [InlineData(0x41)]
    public void ResponsesAndUnsupportedVersionsNeverExecuteWrites(byte flags)
    {
        var map = Map();
        var sim = new InMemorySimTransport(map);
        using var device = new RegForgeClient(map, sim);
        byte[] request = RfgpProtocol.EncodeFrame(37, RfgpCommand.WriteReg,
            [0, 0, 0, 0, 7, 0xA5, 0xB6, 0xC7]);
        request[2] = flags;
        ushort crc = RfgpProtocol.ComputeCrc16(request.AsSpan(2, request.Length - 4));
        request[^2] = (byte)(crc >> 8);
        request[^1] = (byte)crc;
        var reply = RfgpProtocol.DecodeFrame(sim.ExchangeFrame(request));
        Assert.Equal((byte)RfgpStatus.ErrBadCmd, Assert.Single(reply.Payload));
        Assert.Equal(0x123456UL, device.ReadRaw(0));
    }

    [Fact]
    public void RejectEmptyBurstsAndUnexpectedControlPayloads()
    {
        var map = Map();
        var sim = new InMemorySimTransport(map);
        using var device = new RegForgeClient(map, sim);
        Assert.Throws<ArgumentOutOfRangeException>(() => device.BurstRead(0, 0));
        foreach (var command in new[] { RfgpCommand.BurstRead, RfgpCommand.BurstWrite, RfgpCommand.Ping, RfgpCommand.Health })
        {
            byte[] request = RfgpProtocol.EncodeFrame(37, command, new byte[6]);
            var reply = RfgpProtocol.DecodeFrame(sim.ExchangeFrame(request));
            Assert.Equal((byte)RfgpStatus.ErrBadLen, Assert.Single(reply.Payload));
        }
    }

    [Fact]
    public void FrameLengthDoesNotWrapOrDiscardTrailingData()
    {
        byte[] max = RfgpProtocol.EncodeFrame(1, RfgpCommand.BurstRead, new byte[ushort.MaxValue], true);
        Assert.Equal((int)ushort.MaxValue, RfgpProtocol.DecodeFrame(max).Payload.Length);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RfgpProtocol.EncodeFrame(1, RfgpCommand.BurstRead, new byte[ushort.MaxValue + 1], true));
        // Distinguish a truncated frame from surplus bytes. Both must fail
        // before CRC validation, with the actual and declared sizes available.
        var frame = RfgpProtocol.EncodeFrame(1, RfgpCommand.ReadReg, [0, 0, 0, 0]);
        var shortFrame = Assert.Throws<InvalidDataException>(() => RfgpProtocol.DecodeFrame(frame[..^1]));
        Assert.Contains("Truncated RFGP frame: expected 13 bytes, got 12", shortFrame.Message);
        var longFrame = Assert.Throws<InvalidDataException>(() => RfgpProtocol.DecodeFrame([.. max, 0]));
        Assert.Contains("Unexpected bytes after RFGP frame: expected 65544 bytes, got 65545", longFrame.Message);
    }

    [Theory]
    [InlineData(RfgpCommand.WriteReg, "0000000007A5B6C7")]
    [InlineData(RfgpCommand.RmwReg, "00000000FFFFFFA5B6C7")]
    [InlineData(RfgpCommand.BurstWrite, "000000000200102030A5B6C7")]
    public void RejectEveryShortWriteAndExtraPayloadBeforeBusActivity(RfgpCommand command, string hex)
    {
        byte[] valid = Convert.FromHexString(hex);
        var map = Map();
        var transport = new InMemorySimTransport(map);
        using var device = new RegForgeClient(map, transport);
        RfgpStatus Send(byte[] payload)
        {
            var frame = RfgpProtocol.EncodeFrame(37, command, payload);
            var reply = RfgpProtocol.DecodeFrame(transport.ExchangeFrame(frame));
            Assert.Equal(command, reply.Command);
            Assert.Equal(37, reply.Seq);
            return (RfgpStatus)reply.Payload[0];
        }

        // Recompute a valid frame for each payload so rejection cannot be attributed to CRC.
        for (int length = 0; length < valid.Length; length++)
        {
            Assert.Equal(RfgpStatus.ErrBadLen, Send(valid[..length]));
            Assert.Equal(0x123456UL, device.ReadRaw(0));
        }
        Assert.Equal(RfgpStatus.ErrBadLen, Send([.. valid, 0]));
        Assert.Equal(0x123456UL, device.ReadRaw(0));
        Assert.Equal(RfgpStatus.Ok, Send(valid));
        Assert.Equal(0xA5B6C7UL, device.ReadRaw(0));
    }

    [Theory]
    [InlineData(RfgpCommand.ReadReg, 4)]
    [InlineData(RfgpCommand.RmwReg, 4)]
    [InlineData(RfgpCommand.BurstRead, 7)]
    public void AResponseMustHaveExactlyTheRequestedWordCount(RfgpCommand command, int required)
    {
        for (int length = 0; length <= required + 1; length++)
        {
            if (length == required) continue;
            using var device = new RegForgeClient(Map(), new WrongLengthReply(command, length));
            Assert.Throws<InvalidDataException>(() =>
            {
                switch (command)
                {
                    case RfgpCommand.ReadReg: device.ReadRaw(0); break;
                    case RfgpCommand.RmwReg: device.RmwRaw(0, 15, 5); break;
                    case RfgpCommand.BurstRead: device.BurstRead(0, 2, false); break;
                    default: throw new ArgumentOutOfRangeException(nameof(command));
                }
            });
        }
    }

    private sealed class WrongLengthReply(RfgpCommand command, int length) : IRfgpTransport
    {
        public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
        {
            var request = RfgpProtocol.DecodeFrame(txFrame);
            Assert.Equal(command, request.Command);
            return RfgpProtocol.EncodeFrame(request.Seq, command, new byte[length], isResponse: true);
        }

        public void Dispose() { }
    }
}
