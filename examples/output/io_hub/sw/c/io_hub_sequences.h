#pragma once
#include <stdint.h>
#include <stdbool.h>
static inline bool io_hub_wide_aes_key_128_read(void *ctx, bool (*read_word)(void *, uint64_t, uint64_t *), uint64_t out_words[4]) {
    uint64_t data[4];
    if (!read_word(ctx, UINT64_C(0x90), &data[0])) return false;
    if (!read_word(ctx, UINT64_C(0x94), &data[1])) return false;
    if (!read_word(ctx, UINT64_C(0x98), &data[2])) return false;
    if (!read_word(ctx, UINT64_C(0x9C), &data[3])) return false;
    for (unsigned i = 0; i < 4U; ++i) out_words[i] = data[i];
    return true;
}
static inline bool io_hub_wide_aes_key_128_write(void *ctx, bool (*write_word)(void *, uint64_t, uint64_t), const uint64_t words[4]) {
    if (words[0] & ~UINT64_C(0xFFFFFFFF)) return false;
    if (words[1] & ~UINT64_C(0xFFFFFFFF)) return false;
    if (words[2] & ~UINT64_C(0xFFFFFFFF)) return false;
    if (words[3] & ~UINT64_C(0xFFFFFFFF)) return false;
    if (!write_word(ctx, UINT64_C(0x90), words[0])) return false;
    if (!write_word(ctx, UINT64_C(0x94), words[1])) return false;
    if (!write_word(ctx, UINT64_C(0x98), words[2])) return false;
    if (!write_word(ctx, UINT64_C(0x9C), words[3])) return false;
    return true;
}
