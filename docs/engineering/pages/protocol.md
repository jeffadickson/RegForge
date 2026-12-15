# Decoding an RFGP frame

[Manual](index.md) · Compiler and host workflows

Look for A5 5A followed by version and direction, sequence, command and the two-byte little-endian length. A request with an empty payload is nine bytes. A response sets bit 7 of the version byte and echoes the sequence.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
dotnet $cli hse examples/output/spacecraft_ctrl/config/spacecraft_ctrl.regmap.json --sim --ping
```

## What to check

Compute CRC-16/CCITT-FALSE from the version through the last payload byte, starting at 0xFFFF with polynomial 0x1021. Compare the high CRC byte first. Addresses are little-endian even when a register value uses big-endian order. Separate framing errors from a valid response reporting a bus error.

## Validate before issuing a write

A correct CRC only establishes that the received bytes match the checksum. Check the version, direction, command and size separately. Only v1 requests may issue bus operations. The UART bridge rejects starting addresses outside its port width and incrementing bursts that would cross the address limit before issuing the first transfer. This does not guarantee rollback when a later in-range bus transfer fails. PING and HEALTH requests have empty bodies. A 24-bit write needs three value bytes. A one-byte value cannot stand in for the missing bytes.

For successful replies check the response bit, sequence, echoed command and exact payload length. An error may carry only a status byte. In a masked write the enable bit and its data bit require both corresponding byte strobes. See [logical values and byte lanes](lanes.md) for the payload and bus order.

## Inside the example

[src/RegForge.Hse/RfgpProtocol.cs, line 55](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Hse/RfgpProtocol.cs#L55)

```text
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
```

Continue with [Debug UART bridge](out-uart.md).
