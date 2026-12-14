# Bus callbacks use normalized full words and raise on transfer errors.

def read_wide_aes_key_128(read):
    value = 0
    value |= (read(0x90) & 0xFFFFFFFF) << 0
    value |= (read(0x94) & 0xFFFFFFFF) << 32
    value |= (read(0x98) & 0xFFFFFFFF) << 64
    value |= (read(0x9C) & 0xFFFFFFFF) << 96
    return value

def write_wide_aes_key_128(write, value):
    if value < 0 or value.bit_length() > 128: raise ValueError('value outside logical width')
    w0 = ((value >> 0) & 0xFFFFFFFF)
    if w0 & ~0xFFFFFFFF: raise ValueError('reserved bits set')
    w1 = ((value >> 32) & 0xFFFFFFFF)
    if w1 & ~0xFFFFFFFF: raise ValueError('reserved bits set')
    w2 = ((value >> 64) & 0xFFFFFFFF)
    if w2 & ~0xFFFFFFFF: raise ValueError('reserved bits set')
    w3 = ((value >> 96) & 0xFFFFFFFF)
    if w3 & ~0xFFFFFFFF: raise ValueError('reserved bits set')
    write(0x90, w0)
    write(0x94, w1)
    write(0x98, w2)
    write(0x9C, w3)
