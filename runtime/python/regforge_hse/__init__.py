"""RegForge Python Ground Support Equipment (HSE/GSE) runtime package."""

from .regmap import RegMapManifest, RegisterSpec, FieldSpec, LockSpec
from .protocol import (
    RfgpCommand,
    RfgpStatus,
    RfgpFrame,
    crc16_ccitt,
    encode_frame,
    decode_frame,
    pack_word,
    unpack_word,
)
from .transport import InMemorySimTransport, TcpRfgpTransport, SerialRfgpTransport
from .client import RegForgeDevice, PingInfo, HealthInfo

__all__ = [
    "RegMapManifest",
    "RegisterSpec",
    "FieldSpec",
    "LockSpec",
    "RfgpCommand",
    "RfgpStatus",
    "RfgpFrame",
    "crc16_ccitt",
    "encode_frame",
    "decode_frame",
    "pack_word",
    "unpack_word",
    "InMemorySimTransport",
    "TcpRfgpTransport",
    "SerialRfgpTransport",
    "RegForgeDevice",
    "PingInfo",
    "HealthInfo",
]
