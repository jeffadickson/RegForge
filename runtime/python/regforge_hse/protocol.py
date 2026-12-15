"""Wire-exact RFGP v1 checked packet protocol (CRC-16/CCITT-FALSE)."""

from __future__ import annotations
from dataclasses import dataclass
from enum import IntEnum


SOF0 = 0xA5
SOF1 = 0x5A
PROTO_VER = 0x01
RESP_FLAG = 0x80


class RfgpCommand(IntEnum):
    PING = 0x01
    READ_REG = 0x02
    WRITE_REG = 0x03
    BURST_READ = 0x04
    BURST_WRITE = 0x05
    RMW_REG = 0x06
    HEALTH = 0x07


class RfgpStatus(IntEnum):
    OK = 0x00
    ERR_CRC = 0x01
    ERR_BAD_CMD = 0x02
    ERR_BAD_LEN = 0x03
    ERR_BUS_FAULT = 0x04
    ERR_TIMEOUT = 0x05


class UnknownCommandError(ValueError):
    """A correctly framed and CRC-checked packet carried an unknown command."""


@dataclass(frozen=True)
class RfgpFrame:
    ver_flags: int
    seq: int
    cmd: RfgpCommand
    payload: bytes


def crc16_ccitt(data: bytes) -> int:
    """CRC-16/CCITT-FALSE (poly=0x1021, init=0xFFFF) matching Verilog bridge & C# HSE."""
    crc = 0xFFFF
    for b in data:
        crc ^= (b << 8)
        for _ in range(8):
            if crc & 0x8000:
                crc = ((crc << 1) ^ 0x1021) & 0xFFFF
            else:
                crc = (crc << 1) & 0xFFFF
    return crc


def encode_frame(seq: int, cmd: RfgpCommand | int, payload: bytes = b"", is_response: bool = False) -> bytes:
    """Build a single frame. Error responders may need to echo an unknown command byte."""
    if len(payload) > 0xFFFF:
        raise ValueError("RFGP payload exceeds its 16-bit length field")
    ver = PROTO_VER | (RESP_FLAG if is_response else 0)
    header = bytes([ver, seq & 0xFF, int(cmd) & 0xFF, len(payload) & 0xFF, (len(payload) >> 8) & 0xFF])
    body = header + payload
    crc = crc16_ccitt(body)
    return bytes([SOF0, SOF1]) + body + bytes([(crc >> 8) & 0xFF, crc & 0xFF])


def decode_frame(raw: bytes) -> RfgpFrame:
    """Decode exactly one frame. Stream transports delimit adjacent frames before calling."""
    if len(raw) < 9:
        raise ValueError(f"RFGP frame too short: {len(raw)} bytes")
    if raw[0] != SOF0 or raw[1] != SOF1:
        raise ValueError(f"Invalid RFGP SOF: 0x{raw[0]:02X} 0x{raw[1]:02X}")
    plen = raw[5] | (raw[6] << 8)
    if len(raw) < 9 + plen:
        raise ValueError(f"Truncated RFGP frame: expected {9 + plen}, got {len(raw)}")
    if len(raw) > 9 + plen:
        raise ValueError(f"Unexpected bytes after RFGP frame: expected {9 + plen}, got {len(raw)}")
    calc_crc = crc16_ccitt(raw[2 : 7 + plen])
    got_crc = (raw[7 + plen] << 8) | raw[8 + plen]
    if calc_crc != got_crc:
        raise ValueError(f"RFGP CRC-16 mismatch: expected 0x{calc_crc:04X}, got 0x{got_crc:04X}")
    try:
        command = RfgpCommand(raw[4])
    except ValueError as exc:
        raise UnknownCommandError(f"Unknown RFGP command 0x{raw[4]:02X}") from exc
    return RfgpFrame(
        ver_flags=raw[2],
        seq=raw[3],
        cmd=command,
        payload=bytes(raw[7 : 7 + plen]),
    )


def pack_word(value: int, byte_width: int, big_endian: bool) -> bytes:
    return value.to_bytes(byte_width, "big" if big_endian else "little", signed=False)


def unpack_word(data: bytes, big_endian: bool) -> int:
    return int.from_bytes(data, "big" if big_endian else "little", signed=False)
