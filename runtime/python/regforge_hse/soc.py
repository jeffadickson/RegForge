"""System-level HSE/GSE access. Each owned RFGP connection uses leaf-local offsets."""
from __future__ import annotations

from contextlib import ExitStack
from dataclasses import dataclass
from hashlib import sha256
import json
import math
from pathlib import Path
import re
from threading import RLock
from typing import Callable

from .client import RegForgeDevice
from .protocol import PROTO_VER
from .regmap import RegMapManifest


@dataclass(frozen=True)
class SocEndpoint:
    """A generated route. Base address is descriptive and never added to RFGP offsets."""

    path: str
    slot: int
    base_address: int
    manifest: RegMapManifest


class SocClient:
    """Open with SocClient.open(index, factory) and use as a context manager."""

    def __init__(self):
        self._owned = ExitStack()
        self._gate = RLock()
        self._targets = {}
        self.endpoints = ()

    @classmethod
    def open(cls, index: str | Path, factory: Callable[[SocEndpoint], object]) -> SocClient:
        """Check all maps first. Own and ping a fresh transport per leaf, even for identical variants."""
        root = Path(index)
        document = json.loads(root.read_text(encoding="utf-8-sig"))
        if document["version"] != 1 or not document["routes"] or not document["name"]:
            raise ValueError("Unsupported or empty hierarchy")
        endpoints = []
        seen = set()
        for slot, route in enumerate(document["routes"]):
            path = route["path"]
            if (route["slot"] != slot or path.casefold() in seen or
                    not re.fullmatch(r"[A-Za-z][A-Za-z0-9_]*(?:\.[A-Za-z][A-Za-z0-9_]*)*", path)):
                raise ValueError("Invalid hierarchy path or slot")
            seen.add(path.casefold())
            local = root.parent / "modules" / (path.replace(".", "__") + ".regmap.json")
            # Preserve CRLF exactly as emitted. The digest excludes a possible UTF-8 BOM.
            text = local.read_bytes().decode("utf-8-sig")
            if sha256(text.encode()).hexdigest().upper() != route["sha256"]:
                raise ValueError(f"Changed map for {path}")
            manifest = RegMapManifest.from_json(text)
            data = json.loads(text)
            if (manifest.schema_hash != route["schemaHash"] or data["schema"] != "regforge.regmap.v1"
                    or not 1 <= manifest.data_width <= 64 or manifest.byte_width != (manifest.data_width + 7) // 8
                    or data["addr_stride"] < manifest.byte_width or
                    [r.name for r in manifest.registers] != [p["name"] for p in route["ports"]]):
                raise ValueError(f"Invalid map for {path}")
            endpoints.append(SocEndpoint(path, slot, route["baseAddress"], manifest))

        client = cls()
        client.endpoints = tuple(endpoints)
        with ExitStack() as pending:
            for ep in endpoints:
                transport = factory(ep)
                pending.callback(transport.close)
                device = RegForgeDevice(ep.manifest, transport)
                ping = device.ping()
                if (not ping.matches_manifest or ping.proto_ver != PROTO_VER or
                        ping.data_bytes != ep.manifest.byte_width or bool(ping.flags & 1) != ep.manifest.is_big_endian):
                    raise ValueError(f"Device does not match {ep.path}")
                for port in document["routes"][ep.slot]["ports"]:
                    reg = ep.manifest.get_register(port["name"])
                    stem = f"{ep.path}.{reg.name}".casefold()
                    for field in [None, *reg.fields]:
                        key = stem if field is None else stem + "." + field.name.casefold()
                        if key in client._targets:
                            raise ValueError(f"Ambiguous path {key}")
                        client._targets[key] = (device, reg, field, port)
            client._owned = pending.pop_all()
        return client

    def __enter__(self):
        return self

    def __exit__(self, *args):
        self.close()

    def close(self) -> None:
        """Wait for any active sequence, then release every transport."""
        with self._gate:
            self._targets.clear()
            self._owned.close()

    def _resolve(self, path):
        target = self._targets[path.casefold()]
        _, reg, _, port = target
        if (port["restricted"] or port["kind"] not in ("Standard", "Counter")
                or reg.is_lock_register or port["commit"] or port["snapshot"]):
            raise ValueError(f"{path} requires dedicated access")
        return target

    def read(self, path: str) -> int:
        """Read one word or field. Explicit reads may trigger read-clear behavior."""
        with self._gate:
            dev, reg, field, _ = self._resolve(path)
            if all(f.access in ("wo", "wo1", "w1p") for f in ([field] if field else reg.fields)):
                raise ValueError(f"Write-only path {path}")
            word = dev.read_raw(reg.offset)
            return field.extract(word) if field else word

    def write(self, path: str, value: int) -> None:
        """Validate before dispatch. Never apply read-modify-write to mixed side effects."""
        with self._gate:
            dev, reg, field, port = self._resolve(path)
            if port["kind"] != "Standard" or field and field.access in ("ro", "roconst", "rc", "rs"):
                raise ValueError(f"Read-only path {path}")
            direct = all(f.access in ("w1c", "w1s", "w1p", "w1t", "ro", "roconst") for f in reg.fields)
            if not direct and any(f.access not in ("ro", "roconst", "rw") for f in reg.fields):
                raise ValueError("Mixed-effect or unsupported update")
            mask = field.mask if field else sum(f.mask for f in reg.fields if f.access not in ("ro", "roconst"))
            if not mask or not isinstance(value, int) or value & ~(field.raw_mask if field else mask):
                raise ValueError("Value outside writable bits")
            if reg.lock and dev.manifest.get_lock(reg.lock).mode.lower() == "lockuntilreset":
                raise ValueError("Reset-only lock")
            if ((direct and reg.uses_upper_half_write_mask) or
                    (reg.hardening == "shadow" and (reg.uses_upper_half_write_mask or reg.lock))):
                raise ValueError("Unsupported mask or lock combination")
            bits = value << field.lsb if field else value
            if direct or field is None and not reg.uses_upper_half_write_mask:
                dev.write_register(reg.name, bits, auto_unlock=True)
            else:
                dev.write_register_masked(reg.name, mask, bits, auto_unlock=True)

    def _physical(self, path, unit):
        field = self._resolve(path)[2]
        if field is None or (unit is not None and not field.units):
            raise ValueError("Expected a field with matching units")
        field.raw_to_physical(0, unit)
        return field

    def read_physical(self, path: str, unit: str | None = None) -> float:
        """Validate the requested unit before touching the device."""
        with self._gate:
            field = self._physical(path, unit)
            return field.raw_to_physical(self.read(path), unit)

    def write_physical(self, path: str, value: float, unit: str | None = None) -> int:
        """Return the requested raw code after a successful physical write."""
        with self._gate:
            if not math.isfinite(value):
                raise ValueError("Expected a finite physical value")
            raw = self._physical(path, unit).physical_to_raw(value, unit)
            self.write(path, raw)
            return raw
