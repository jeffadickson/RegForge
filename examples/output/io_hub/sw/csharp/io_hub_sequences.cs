// Callbacks transfer a complete logical word at a byte offset and throw on bus errors.
using System;
using System.Numerics;
public static class io_hub_Sequences
{
    public static BigInteger Read_Wide_AES_KEY_128(Func<ulong,ulong> read)
    {
        BigInteger value = 0;
        value |= (BigInteger)(read(0x90) & 0xFFFFFFFF) << 0;
        value |= (BigInteger)(read(0x94) & 0xFFFFFFFF) << 32;
        value |= (BigInteger)(read(0x98) & 0xFFFFFFFF) << 64;
        value |= (BigInteger)(read(0x9C) & 0xFFFFFFFF) << 96;
        return value;
    }
    public static void Write_Wide_AES_KEY_128(Action<ulong,ulong> write, BigInteger value)
    {
        if (value.Sign < 0 || value.GetBitLength() > 128) throw new ArgumentOutOfRangeException(nameof(value));
        ulong w0 = (ulong)((value >> 0) & 0xFFFFFFFF);
        if ((w0 & ~0xFFFFFFFFUL) != 0) throw new ArgumentOutOfRangeException(nameof(value));
        ulong w1 = (ulong)((value >> 32) & 0xFFFFFFFF);
        if ((w1 & ~0xFFFFFFFFUL) != 0) throw new ArgumentOutOfRangeException(nameof(value));
        ulong w2 = (ulong)((value >> 64) & 0xFFFFFFFF);
        if ((w2 & ~0xFFFFFFFFUL) != 0) throw new ArgumentOutOfRangeException(nameof(value));
        ulong w3 = (ulong)((value >> 96) & 0xFFFFFFFF);
        if ((w3 & ~0xFFFFFFFFUL) != 0) throw new ArgumentOutOfRangeException(nameof(value));
        write(0x90, w0);
        write(0x94, w1);
        write(0x98, w2);
        write(0x9C, w3);
    }
}
