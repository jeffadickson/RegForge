"""Pythonic Ground Support Equipment (HSE/GSE) device client."""

from __future__ import annotations
from dataclasses import dataclass
from pathlib import Path
import struct
from typing import Dict, List

from .protocol import PROTO_VER, RESP_FLAG, RfgpCommand, RfgpStatus, decode_frame, encode_frame, pack_word, unpack_word
from .regmap import FieldSpec, RegMapManifest, RegisterSpec


@dataclass(frozen=True)
class PingInfo:
    proto_ver: int
    data_bytes: int
    flags: int
    schema_hash: int
    matches_manifest: bool


@dataclass(frozen=True)
class HealthInfo:
    flags: int
    parity_errors: int
    secded_sbe: int
    secded_dbe: int
    tmr_mismatches: int
    lock_errors: int
    shadow_errors: int
    bus_errors: int

    @property
    def is_healthy(self) -> bool:
        return (self.flags & 0x7F) == 0


class _FieldAccessor:
    def __init__(self, dev: "RegForgeDevice", reg: RegisterSpec, fld: FieldSpec):
        self._dev = dev
        self._reg = reg
        self._fld = fld

    def read(self) -> int:
        return self._fld.extract(self._dev.read_raw(self._reg.offset))

    def write(self, value: int, auto_unlock: bool = False) -> None:
        self._dev.write_field(self._reg.name, self._fld.name, value, auto_unlock=auto_unlock)

    def read_physical(self, unit: str | None = None) -> float:
        return self._fld.raw_to_physical(self.read(), target_unit=unit)

    def write_physical(self, phys_value: float, unit: str | None = None, auto_unlock: bool = False) -> None:
        self.write(self._fld.physical_to_raw(phys_value, source_unit=unit), auto_unlock=auto_unlock)

    def __getattr__(self, attr: str):
        if self._fld.units:
            if attr.startswith("read_") and len(attr) > 5:
                target_u = attr[5:]
                return lambda: self.read_physical(unit=target_u)
            if attr.startswith("write_") and len(attr) > 6:
                src_u = attr[6:]
                return lambda v, auto_unlock=False: self.write_physical(v, unit=src_u, auto_unlock=auto_unlock)
        raise AttributeError(f"Field '{self._fld.name}' has no attribute '{attr}'")


class _RegAccessor:
    def __init__(self, dev: "RegForgeDevice", reg: RegisterSpec):
        self._dev = dev
        self._reg = reg

    def read(self) -> int:
        return self._dev.read_raw(self._reg.offset)

    def write(self, value: int, auto_unlock: bool = False) -> None:
        self._dev.write_register(self._reg.name, value, auto_unlock=auto_unlock)

    def write_masked(self, mask: int, value: int, auto_unlock: bool = False) -> None:
        self._dev.write_register_masked(self._reg.name, mask, value, auto_unlock=auto_unlock)

    def __getattr__(self, field_name: str) -> _FieldAccessor:
        return _FieldAccessor(self._dev, self._reg, self._reg.get_field(field_name))


class _RegNamespace:
    def __init__(self, dev: "RegForgeDevice"):
        self._dev = dev

    def __getattr__(self, reg_name: str) -> _RegAccessor:
        return _RegAccessor(self._dev, self._dev.manifest.get_register(reg_name))


class RegForgeDevice:
    """High-level Python GSE/HSE device controller backed by .regmap.json + RFGP v1."""

    def __init__(self, manifest: RegMapManifest, transport):
        self.manifest = manifest
        self._transport = transport
        self._seq = 0
        self.regs = _RegNamespace(self)

    @classmethod
    def from_manifest(cls, path: str | Path, transport) -> "RegForgeDevice":
        return cls(RegMapManifest.load(path), transport)

    def _send(self, cmd: RfgpCommand, payload: bytes = b"", *, reply_bytes: int = 1):
        self._seq = (self._seq + 1) & 0xFF
        tx = encode_frame(self._seq, cmd, payload, is_response=False)
        rx = self._transport.exchange_frame(tx)
        frame = decode_frame(rx)
        if frame.ver_flags != (PROTO_VER | RESP_FLAG) or frame.cmd != cmd:
            raise RuntimeError(f"Expected an RFGP v1 response to {cmd.name}")
        if frame.seq != self._seq:
            raise RuntimeError(f"RFGP seq mismatch: sent {self._seq}, got {frame.seq}")
        if not frame.payload or frame.payload[0] != RfgpStatus.OK:
            st = RfgpStatus(frame.payload[0]) if frame.payload else RfgpStatus.ERR_TIMEOUT
            raise RuntimeError(f"RFGP {cmd.name} failed: {st.name}")
        # An error response may contain only status. A successful response has
        # a fixed shape, even though int.from_bytes accepts a short slice.
        if len(frame.payload) != reply_bytes:
            raise RuntimeError(f"RFGP {cmd.name} expected {reply_bytes} response bytes, got {len(frame.payload)}")
        return frame

    def ping(self) -> PingInfo:
        resp = self._send(RfgpCommand.PING, reply_bytes=8)
        _, ver, dbytes, flags, shash = struct.unpack("<BBBBI", resp.payload[:8])
        return PingInfo(ver, dbytes, flags, shash, shash == self.manifest.schema_hash)

    def read_health(self) -> HealthInfo:
        resp = self._send(RfgpCommand.HEALTH, reply_bytes=9)
        return HealthInfo(*resp.payload[1:9])

    def _select_member(self, name: str, index: int) -> int:
        port = self.manifest.get_register(name)
        route = port.indirect
        if route is None:
            raise ValueError(f"Register '{name}' has no bank")
        if not 0 <= index < route.count:
            raise IndexError(index)
        self.write_raw(route.offset, index << route.shift)
        return port.offset

    def read_indexed(self, name: str, index: int) -> int:
        """Select then read. The caller serializes other bus masters."""
        return self.read_raw(self._select_member(name, index))

    def write_indexed(self, name: str, index: int, value: int, wstrb: int = 0xFF) -> None:
        """Select then write in two ordered bus operations."""
        self.write_raw(self._select_member(name, index), value, wstrb)

    def read_raw(self, offset: int) -> int:
        resp = self._send(RfgpCommand.READ_REG, struct.pack("<I", offset), reply_bytes=1 + self.manifest.byte_width)
        return unpack_word(resp.payload[1 : 1 + self.manifest.byte_width], self.manifest.is_big_endian)

    def write_raw(self, offset: int, value: int, wstrb: int = 0xFF) -> None:
        bw = self.manifest.byte_width
        payload = struct.pack("<IB", offset, wstrb) + pack_word(value, bw, self.manifest.is_big_endian)
        self._send(RfgpCommand.WRITE_REG, payload)

    def rmw_raw(self, offset: int, mask: int, value: int) -> int:
        bw = self.manifest.byte_width
        be = self.manifest.is_big_endian
        payload = struct.pack("<I", offset) + pack_word(mask, bw, be) + pack_word(value, bw, be)
        resp = self._send(RfgpCommand.RMW_REG, payload, reply_bytes=1 + bw)
        return unpack_word(resp.payload[1 : 1 + bw], be)

    def burst_read(self, offset: int, count: int, increment: bool = True) -> List[int]:
        bw = self.manifest.byte_width
        be = self.manifest.is_big_endian
        if not 1 <= count <= 255:
            raise ValueError("RFGP burst count must be 1..255")
        resp = self._send(RfgpCommand.BURST_READ, struct.pack("<IBB", offset, count, 1 if increment else 0),
                          reply_bytes=1 + count * bw)
        return [unpack_word(resp.payload[1 + i * bw : 1 + (i + 1) * bw], be) for i in range(count)]

    def unlock(self, lock_name: str) -> None:
        lk = self.manifest.get_lock(lock_name)
        if lk.mode.lower() == "lockuntilreset":
            return
        for key in lk.keys:
            self.write_raw(lk.offset, key)

    def write_register(self, reg_name: str, value: int, auto_unlock: bool = False) -> None:
        r = self.manifest.get_register(reg_name)
        if auto_unlock and r.lock:
            self.unlock(r.lock)
        if r.hardening.lower() == "shadow":
            self.write_raw(r.offset, value)
            self.write_raw(r.offset, value)
        else:
            self.write_raw(r.offset, value)

    def write_register_masked(self, reg_name: str, mask: int, value: int, auto_unlock: bool = False) -> None:
        r = self.manifest.get_register(reg_name)
        if auto_unlock and r.lock:
            self.unlock(r.lock)
        if r.uses_upper_half_write_mask:
            half = r.width // 2
            lo_m = (1 << half) - 1
            m = mask & lo_m
            self.write_raw(r.offset, (m << half) | (value & m))
        elif r.hardening.lower() == "shadow":
            cur = self.read_raw(r.offset)
            nxt = (cur & ~mask) | (value & mask)
            self.write_raw(r.offset, nxt)
            self.write_raw(r.offset, nxt)
        else:
            self.rmw_raw(r.offset, mask, value)

    def write_field(self, reg_name: str, field_name: str, field_value: int, auto_unlock: bool = False) -> None:
        r = self.manifest.get_register(reg_name)
        f = r.get_field(field_name)
        self.write_register_masked(reg_name, f.mask, (field_value & f.raw_mask) << f.lsb, auto_unlock=auto_unlock)

    def send_mailbox_group(self, group_name: str, values: Dict[str, int]) -> None:
        """Stage all non-commit registers in a multi-register CDC mailbox group and write the commit register last."""
        members = sorted(
            [r for r in self.manifest.registers if (r.mailbox_group or "").lower() == group_name.lower()],
            key=lambda x: x.offset,
        )
        if not members:
            raise KeyError(f"Mailbox group '{group_name}' not found")
        commit = next((m for m in members if m.mailbox_commit), members[-1])
        for m in members:
            if m is not commit and m.name in values:
                self.write_raw(m.offset, values[m.name])
        self.write_raw(commit.offset, values.get(commit.name, commit.reset_value))

    def dump_all(self) -> Dict[str, int]:
        return {r.name: self.read_raw(r.offset) for r in self.manifest.registers}

    def trigger_ecc_scrub(self, keep_auto_scrub: bool = True) -> None:
        """Trigger an immediate on-demand hardware ECC/TMR scrub sweep via RF_SCRUB_CTRL."""
        r = self.manifest.get_register("RF_SCRUB_CTRL")
        self.write_raw(r.offset, (1 if keep_auto_scrub else 0) | 2)

    def diff_snapshot(self, baseline: Dict[str, int]) -> Dict[str, tuple[int, int]]:
        """Compare live register values against a saved baseline dict."""
        diffs: Dict[str, tuple[int, int]] = {}
        for name, expected in baseline.items():
            live = self.read_raw(self.manifest.get_register(name).offset)
            if live != expected:
                diffs[name] = (expected, live)
        return diffs
