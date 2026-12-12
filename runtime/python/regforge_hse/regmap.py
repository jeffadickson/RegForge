"""Dynamic loader for RegForge .regmap.json manifests."""

from __future__ import annotations
from dataclasses import dataclass, field
import json
from pathlib import Path
from typing import Dict, List, Optional


@dataclass(frozen=True)
class FieldSpec:
    name: str
    lsb: int
    msb: int
    width: int
    mask: int
    access: str
    hw_access: str
    reset_value: int
    enum_type: Optional[str] = None
    units: Optional[str] = None
    unit_suffix: Optional[str] = None
    scale: Optional[float] = None
    phys_offset: Optional[float] = None
    phys_min: Optional[float] = None
    phys_max: Optional[float] = None
    signed: bool = False
    description: str = ""

    @property
    def raw_mask(self) -> int:
        return (1 << self.width) - 1

    def extract(self, reg_val: int) -> int:
        return (reg_val >> self.lsb) & self.raw_mask

    def insert(self, reg_val: int, field_val: int) -> int:
        return (reg_val & ~self.mask) | ((field_val & self.raw_mask) << self.lsb)

    def raw_to_physical(self, raw_val: int) -> float:
        if self.scale is None or self.scale == 0.0:
            raise ValueError(f"Field '{self.name}' does not define a physical scale.")
        u = raw_val & self.raw_mask
        if self.signed and (u & (1 << (self.width - 1))):
            u -= (1 << self.width)
        return float(u) * self.scale + (self.phys_offset or 0.0)

    def physical_to_raw(self, phys_val: float) -> int:
        if self.scale is None or self.scale == 0.0:
            raise ValueError(f"Field '{self.name}' does not define a physical scale.")
        val = float(phys_val)
        if self.phys_min is not None and val < self.phys_min:
            val = self.phys_min
        if self.phys_max is not None and val > self.phys_max:
            val = self.phys_max
        scaled = (val - (self.phys_offset or 0.0)) / self.scale
        q = int(scaled + 0.5) if scaled >= 0.0 else int(scaled - 0.5)
        return q & self.raw_mask


@dataclass(frozen=True)
class RegisterSpec:
    name: str
    offset: int
    width: int
    reset_value: int
    description: str
    hardening: str
    scrub: bool
    write_mask: str
    lock: Optional[str]
    clock_domain: str
    cdc: str
    is_lock_register: bool
    auto_generated: bool
    mailbox_group: Optional[str] = None
    mailbox_commit: bool = False
    fields: List[FieldSpec] = field(default_factory=list)

    @property
    def uses_upper_half_write_mask(self) -> bool:
        return self.write_mask.lower() == "upperhalf"

    def get_field(self, name: str) -> FieldSpec:
        for f in self.fields:
            if f.name.lower() == name.lower():
                return f
        raise KeyError(f"Field '{name}' not found in register '{self.name}'")


@dataclass(frozen=True)
class LockSpec:
    name: str
    offset: int
    mode: str
    keys: List[int]
    timeout_cycles: int = 0
    description: str = ""


@dataclass
class RegMapManifest:
    name: str
    version: str
    description: str
    schema_hash: int
    addr_width: int
    data_width: int
    byte_width: int
    endian: str
    bus_endian: str
    bit_order: str
    bit_packing: str
    locks: List[LockSpec]
    enums: Dict[str, Dict[int, str]]
    registers: List[RegisterSpec]

    @property
    def is_big_endian(self) -> bool:
        return self.endian.lower() == "big"

    def get_register(self, name: str) -> RegisterSpec:
        for r in self.registers:
            if r.name.lower() == name.lower():
                return r
        raise KeyError(f"Register '{name}' not found in manifest '{self.name}'")

    def get_lock(self, name: str) -> LockSpec:
        for lk in self.locks:
            if lk.name.lower() == name.lower():
                return lk
        raise KeyError(f"Lock '{name}' not found in manifest '{self.name}'")

    @classmethod
    def load(cls, path: str | Path) -> "RegMapManifest":
        return cls.from_json(Path(path).read_text(encoding="utf-8"))

    @classmethod
    def from_json(cls, text: str) -> "RegMapManifest":
        raw = json.loads(text)
        enums: Dict[str, Dict[int, str]] = {}
        for e in raw.get("enums", []):
            enums[e["name"]] = {int(en["value"]): en["name"] for en in e.get("entries", [])}

        locks = [
            LockSpec(
                name=lk["name"],
                offset=int(lk["offset"]),
                mode=lk.get("mode", "sticky"),
                keys=[int(k) for k in lk.get("keys", [])],
                timeout_cycles=int(lk.get("timeout_cycles", 0)),
                description=lk.get("description", ""),
            )
            for lk in raw.get("locks", [])
        ]

        registers = []
        for r in raw.get("registers", []):
            fields = [
                FieldSpec(
                    name=f["name"],
                    lsb=int(f["lsb"]),
                    msb=int(f["msb"]),
                    width=int(f["width"]),
                    mask=int(f["mask"]),
                    access=f.get("access", "rw"),
                    hw_access=f.get("hw_access", "read"),
                    reset_value=int(f.get("reset_value", 0)),
                    enum_type=f.get("enum_type"),
                    units=f.get("units"),
                    unit_suffix=f.get("unit_suffix"),
                    scale=float(f["scale"]) if f.get("scale") is not None else None,
                    phys_offset=float(f["phys_offset"]) if f.get("phys_offset") is not None else None,
                    phys_min=float(f["phys_min"]) if f.get("phys_min") is not None else None,
                    phys_max=float(f["phys_max"]) if f.get("phys_max") is not None else None,
                    signed=bool(f.get("signed", False)),
                    description=f.get("description", ""),
                )
                for f in r.get("fields", [])
            ]
            registers.append(
                RegisterSpec(
                    name=r["name"],
                    offset=int(r["offset"]),
                    width=int(r.get("width", raw.get("data_width", 32))),
                    reset_value=int(r.get("reset_value", 0)),
                    description=r.get("description", ""),
                    hardening=r.get("hardening", "none"),
                    scrub=bool(r.get("scrub", False)),
                    write_mask=r.get("write_mask", "bytestrobe"),
                    lock=r.get("lock"),
                    clock_domain=r.get("clock_domain", "bus_clk"),
                    cdc=r.get("cdc", "none"),
                    is_lock_register=bool(r.get("is_lock_register", False)),
                    auto_generated=bool(r.get("auto_generated", False)),
                    mailbox_group=r.get("mailbox_group"),
                    mailbox_commit=bool(r.get("mailbox_commit", False)),
                    fields=fields,
                )
            )

        return cls(
            name=raw["name"],
            version=raw.get("version", "1.0.0"),
            description=raw.get("description", ""),
            schema_hash=int(raw["schema_hash_u32"]),
            addr_width=int(raw.get("addr_width", 12)),
            data_width=int(raw.get("data_width", 32)),
            byte_width=int(raw.get("byte_width", 4)),
            endian=raw.get("endian", "little"),
            bus_endian=raw.get("bus_endian", "little"),
            bit_order=raw.get("bit_order", "lsb0"),
            bit_packing=raw.get("bit_packing", "packedviews"),
            locks=locks,
            enums=enums,
            registers=registers,
        )
