namespace RegForge.Hse;

public enum RfgpCommand : byte
{
    Ping       = 0x01,
    ReadReg    = 0x02,
    WriteReg   = 0x03,
    BurstRead  = 0x04,
    BurstWrite = 0x05,
    RmwReg     = 0x06,
    Health     = 0x07
}

public enum RfgpStatus : byte
{
    Ok          = 0x00,
    ErrCrc      = 0x01,
    ErrBadCmd   = 0x02,
    ErrBadLen   = 0x03,
    ErrBusFault = 0x04,
    ErrTimeout  = 0x05
}

public sealed record RfgpFrame(
    byte VerFlags,
    byte Seq,
    RfgpCommand Command,
    byte[] Payload);

/// <summary>
/// Wire-exact encoder/decoder for the RegForge Ground-Support Protocol (RFGP v1).
/// Matches the synthesizable Verilog Debug UART Bridge bit-for-bit:
/// [0xA5][0x5A][VER_FLAGS][SEQ][CMD][LEN_LO][LEN_HI][PAYLOAD...][CRC16_HI][CRC16_LO]
/// CRC-16/CCITT-FALSE: poly=0x1021, init=0xFFFF over [VER_FLAGS .. PAYLOAD].
/// </summary>
public static class RfgpProtocol
{
    public const byte Sof0 = 0xA5;
    public const byte Sof1 = 0x5A;
    public const byte ProtoVer = 0x01;
    public const byte ResponseFlag = 0x80;

    public static ushort ComputeCrc16(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (byte b in data)
        {
            crc ^= (ushort)(b << 8);
            for (int i = 0; i < 8; i++)
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
        }
        return crc;
    }

    public static byte[] EncodeFrame(byte seq, RfgpCommand cmd, ReadOnlySpan<byte> payload, bool isResponse = false)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(payload.Length, (int)ushort.MaxValue);
        var buf = new byte[9 + payload.Length];
        buf[0] = Sof0;
        buf[1] = Sof1;
        buf[2] = (byte)(ProtoVer | (isResponse ? ResponseFlag : 0));
        buf[3] = seq;
        buf[4] = (byte)cmd;
        buf[5] = (byte)(payload.Length & 0xFF);
        buf[6] = (byte)((payload.Length >> 8) & 0xFF);
        payload.CopyTo(buf.AsSpan(7));
        ushort crc = ComputeCrc16(buf.AsSpan(2, 5 + payload.Length));
        buf[7 + payload.Length] = (byte)(crc >> 8);
        buf[8 + payload.Length] = (byte)(crc & 0xFF);
        return buf;
    }

    /// <summary>Decode one frame. Stream transports must delimit successive frames first.</summary>
    public static RfgpFrame DecodeFrame(ReadOnlySpan<byte> raw)
    {
        if (raw.Length < 9)
            throw new InvalidDataException($"RFGP frame too short ({raw.Length} bytes).");
        if (raw[0] != Sof0 || raw[1] != Sof1)
            throw new InvalidDataException($"Invalid RFGP SOF: 0x{raw[0]:X2} 0x{raw[1]:X2}.");

        int len = raw[5] | (raw[6] << 8);
        if (raw.Length < 9 + len)
            throw new InvalidDataException($"Truncated RFGP frame: expected {9 + len} bytes, got {raw.Length}.");
        if (raw.Length > 9 + len)
            throw new InvalidDataException($"Unexpected bytes after RFGP frame: expected {9 + len} bytes, got {raw.Length}.");

        ushort expectedCrc = ComputeCrc16(raw.Slice(2, 5 + len));
        ushort gotCrc = (ushort)((raw[7 + len] << 8) | raw[8 + len]);
        if (expectedCrc != gotCrc)
            throw new InvalidDataException($"RFGP CRC-16 mismatch: expected 0x{expectedCrc:X4}, got 0x{gotCrc:X4}.");

        return new RfgpFrame(raw[2], raw[3], (RfgpCommand)raw[4], raw.Slice(7, len).ToArray());
    }

    public static void PackWord(ulong value, Span<byte> dst, int byteWidth, bool bigEndian)
    {
        for (int i = 0; i < byteWidth; i++)
        {
            int shift = bigEndian ? (byteWidth - 1 - i) * 8 : i * 8;
            dst[i] = (byte)((value >> shift) & 0xFF);
        }
    }

    public static ulong UnpackWord(ReadOnlySpan<byte> src, int byteWidth, bool bigEndian)
    {
        ulong v = 0;
        for (int i = 0; i < byteWidth; i++)
        {
            int shift = bigEndian ? (byteWidth - 1 - i) * 8 : i * 8;
            v |= (ulong)src[i] << shift;
        }
        return v;
    }
}
