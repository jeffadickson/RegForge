"""Translators in Python between RegForge Cameo-Reg (.rfg) and the Top 3 open-source register utilities:
1. PeakRDL / SystemRDL 2.0 (.rdl)
2. hdl-registers (.toml)
3. OpenTitan reggen (.hjson)
"""

from __future__ import annotations
import argparse
from dataclasses import dataclass, field
from pathlib import Path
import re
import tomllib
from typing import Dict, List, Optional


@dataclass
class TrField:
    name: str
    msb: int
    lsb: int
    access: str = "rw"
    hw: str = "r"
    reset: int = 0
    desc: str = ""
    enum_type: Optional[str] = None


@dataclass
class TrReg:
    name: str
    offset: int
    desc: str = ""
    hardening: str = "none"
    lock: Optional[str] = None
    fields: List[TrField] = field(default_factory=list)


@dataclass
class TrLock:
    name: str
    offset: int
    mode: str = "lock_until_reset"
    desc: str = ""


@dataclass
class TrEnum:
    name: str
    width: int
    entries: List[tuple[str, int, str]] = field(default_factory=list)


@dataclass
class TrBlock:
    name: str
    data_width: int = 32
    addr_width: int = 12
    endian: str = "little"
    bit_order: str = "lsb0"
    enums: List[TrEnum] = field(default_factory=list)
    locks: List[TrLock] = field(default_factory=list)
    registers: List[TrReg] = field(default_factory=list)


def _parse_int(s: str) -> int:
    s = str(s).strip().strip('"').strip("'").replace("_", "")
    if s.lower().startswith("0x"):
        return int(s[2:], 16)
    if s.lower().startswith("0b"):
        return int(s[2:], 2)
    return int(s) if s.isdigit() else 0


def _ident(s: str) -> str:
    out = re.sub(r"[^A-Za-z0-9_]", "_", s)
    return ("_" + out) if not out or out[0].isdigit() else out


# -----------------------------------------------------------------------------
# 1. PeakRDL / SystemRDL 2.0 (.rdl) -> TrBlock
# -----------------------------------------------------------------------------
def parse_systemrdl(src: str) -> TrBlock:
    clean = re.sub(r"//[^\n]*", "", src)
    clean = re.sub(r"/\*[\s\S]*?\*/", "", clean)
    m = re.search(r"\baddrmap\s+(\w+)\s*\{([\s\S]*)\}\s*;?", clean)
    if not m:
        raise ValueError("No SystemRDL addrmap found")
    blk = TrBlock(name=_ident(m.group(1)))
    body = m.group(2)
    if re.search(r"\bbigendian\s*;", body):
        blk.endian = "big"
    if re.search(r"\bmsb0\s*;", body):
        blk.bit_order = "msb0"

    auto_off = 0
    reg_pat = re.compile(r"\breg\s*(?:\w+\s*)?\{([^{}]*(?:\{[^{}]*\}[^{}]*)*)\}\s*(\w+)\s*(?:@\s*(0x[0-9A-Fa-f_]+|\d+))?\s*;")
    fld_pat = re.compile(r"\bfield\s*\{([^{}]*)\}\s*(\w+)\s*\[\s*(\d+)(?:\s*:\s*(\d+))?\s*\](?:\s*=\s*(0x[0-9A-Fa-f_]+|\d+))?\s*;")

    for rm in reg_pat.finditer(body):
        rb, rname, roff_s = rm.group(1), rm.group(2), rm.group(3)
        roff = _parse_int(roff_s) if roff_s else auto_off
        dm = re.search(r'\bdesc\s*=\s*"([^"]*)"', rb)
        hard = "parity_even" if re.search(r"\bparitycheck\s*(?:=\s*true)?\s*;", rb) else "none"
        hm = re.search(r'\brf_hardening\s*=\s*"([^"]*)"', rb)
        if hm:
            hard = hm.group(1)
        reg = TrReg(name=rname, offset=roff, desc=dm.group(1) if dm else "", hardening=hard)
        for fm in fld_pat.finditer(rb):
            fb, fname, a_s, b_s, rst_s = fm.groups()
            a, b = int(a_s), int(b_s) if b_s else int(a_s)
            msb, lsb = max(a, b), min(a, b)
            acc = "rw"
            if re.search(r"\bonwrite\s*=\s*woclr\b|\bwoclr\b", fb):
                acc = "w1c"
            elif re.search(r"\bsinglepulse\b", fb):
                acc = "w1p"
            else:
                swm = re.search(r"\bsw\s*=\s*(\w+)\s*;", fb)
                if swm:
                    acc = {"r": "ro", "w": "wo"}.get(swm.group(1).lower(), "rw")
            hw = "w" if acc == "ro" else "r"
            hwm = re.search(r"\bhw\s*=\s*(\w+)\s*;", fb)
            if hwm:
                hw = {"r": "r", "w": "w", "rw": "rw", "na": "none"}.get(hwm.group(1).lower(), hw)
            fdm = re.search(r'\bdesc\s*=\s*"([^"]*)"', fb)
            reg.fields.append(TrField(fname, msb, lsb, acc, hw, _parse_int(rst_s) if rst_s else 0, fdm.group(1) if fdm else ""))
        blk.registers.append(reg)
        auto_off = roff + 4
    return blk


# -----------------------------------------------------------------------------
# 2. hdl-registers (.toml) -> TrBlock
# -----------------------------------------------------------------------------
def parse_hdl_registers_toml(src: str, block_name: str = "hdl_regs_block") -> TrBlock:
    data = tomllib.loads(src)
    blk = TrBlock(name=_ident(block_name))
    offset = 0
    for rname, rcfg in data.items():
        if not isinstance(rcfg, dict):
            continue
        mode = str(rcfg.get("mode", "r_w")).lower()
        acc = {"r": "ro", "w": "wo", "wpulse": "w1p", "r_wpulse": "w1p"}.get(mode, "rw")
        hw = "w" if acc == "ro" else "r"
        reg = TrReg(name=rname.upper(), offset=offset, desc=str(rcfg.get("description", "")))
        cursor = 0
        for fname, fcfg in rcfg.items():
            if not isinstance(fcfg, dict):
                continue
            ftype = str(fcfg.get("type", "bit")).lower()
            elements = fcfg.get("element")
            enum_name = None
            if isinstance(elements, dict) and elements:
                enum_name = f"{rname.title().replace('_','')}{fname.title().replace('_','')}Enum"
                entries = [(k.upper(), idx, str(v)) for idx, (k, v) in enumerate(elements.items())]
                width = max(1, (len(entries) - 1).bit_length())
                blk.enums.append(TrEnum(enum_name, width, entries))
                dv_raw = str(fcfg.get("default_value", ""))
                rst = next((val for ename, val, _ in entries if ename.lower() == dv_raw.lower()), 0)
            else:
                width = 1 if ftype == "bit" else int(fcfg.get("width", 1))
                dv = str(fcfg.get("default_value", "0")).replace("_", "")
                rst = int(dv, 2) if dv and all(c in "01" for c in dv) else _parse_int(dv)
            reg.fields.append(TrField(fname.upper(), cursor + width - 1, cursor, acc, hw, rst, str(fcfg.get("description", "")), enum_name))
            cursor += width
        if not reg.fields:
            reg.fields.append(TrField("VALUE", 31, 0, acc, hw, 0, reg.desc))
        blk.registers.append(reg)
        offset += 4
    return blk


# -----------------------------------------------------------------------------
# 3. OpenTitan reggen (.hjson) -> TrBlock
# -----------------------------------------------------------------------------
def _extract_balanced(s: str, open_idx: int, oc: str, cc: str) -> str:
    depth, in_str = 0, False
    for i in range(open_idx, len(s)):
        c = s[i]
        if c == '"' and (i == 0 or s[i - 1] != "\\"):
            in_str = not in_str
        if in_str:
            continue
        if c == oc:
            depth += 1
        elif c == cc:
            depth -= 1
            if depth == 0:
                return s[open_idx + 1 : i]
    return s[open_idx + 1 :]


def _split_objects(body: str) -> List[str]:
    objs, depth, start, in_str = [], 0, -1, False
    for i, c in enumerate(body):
        if c == '"' and (i == 0 or body[i - 1] != "\\"):
            in_str = not in_str
        if in_str:
            continue
        if c == "{":
            if depth == 0:
                start = i
            depth += 1
        elif c == "}":
            depth -= 1
            if depth == 0 and start >= 0:
                objs.append(body[start : i + 1])
                start = -1
    return objs


def parse_opentitan_hjson(src: str) -> TrBlock:
    clean = re.sub(r"/\*[\s\S]*?\*/", "", src)
    clean = re.sub(r"(?m)^\s*#.*$", "", clean)
    clean = re.sub(r"//[^\n]*", "", clean)
    nm = re.search(r'\bname\s*:\s*"([^"]+)"', clean)
    blk = TrBlock(name=_ident(nm.group(1) if nm else "opentitan_ip"))
    rwm = re.search(r'\bregwidth\s*:\s*"?(\d+)"?', clean)
    if rwm:
        blk.data_width = int(rwm.group(1))

    rpos = clean.lower().find("registers")
    if rpos < 0:
        raise ValueError("No registers list in Hjson")
    arr_start = clean.find("[", rpos)
    regs_body = _extract_balanced(clean, arr_start, "[", "]")
    raw_objs = [(obj, idx * (blk.data_width // 8)) for idx, obj in enumerate(_split_objects(regs_body)) if re.search(r'\bname\s*:\s*"([^"]+)"', obj)]

    regwens = set()
    for obj, _ in raw_objs:
        rm = re.search(r'\bregwen\s*:\s*"([^"]+)"', obj)
        if rm and rm.group(1).strip():
            regwens.add(rm.group(1).strip().lower())

    sw_map = {"ro": "ro", "wo": "wo", "rw1c": "w1c", "rw1s": "w1s", "rw0c": "w0c", "rc": "rc"}
    hw_map = {"hwo": "w", "hrw": "rw", "none": "none", "hro": "r"}

    for obj, off in raw_objs:
        rname = re.search(r'\bname\s*:\s*"([^"]+)"', obj).group(1)  # type: ignore
        dm = re.search(r'\bdesc\s*:\s*"([^"]*)"', obj)
        rdesc = dm.group(1) if dm else ""
        if rname.lower() in regwens:
            blk.locks.append(TrLock(name=rname, offset=off, mode="lock_until_reset", desc=rdesc))
            continue
        reg_sw_m = re.search(r'\bswaccess\s*:\s*"([^"]+)"', obj)
        reg_hw_m = re.search(r'\bhwaccess\s*:\s*"([^"]+)"', obj)
        reg_sw = reg_sw_m.group(1) if reg_sw_m else "rw"
        reg_hw = reg_hw_m.group(1) if reg_hw_m else "hro"
        rw_ref = re.search(r'\bregwen\s*:\s*"([^"]+)"', obj)
        shadowed = bool(re.search(r'\bshadowed\s*:\s*"?true"?', obj, re.IGNORECASE))
        reg = TrReg(name=rname, offset=off, desc=rdesc, hardening="shadow" if shadowed else "none", lock=rw_ref.group(1) if rw_ref else None)

        fpos = obj.lower().find("fields")
        if fpos >= 0:
            farr = obj.find("[", fpos)
            fbody = _extract_balanced(obj, farr, "[", "]")
            for fi, fobj in enumerate(_split_objects(fbody)):
                bm = re.search(r'\bbits\s*:\s*"([^"]+)"', fobj)
                bparts = (bm.group(1) if bm else "0").split(":")
                msb = int(bparts[0].strip())
                lsb = int(bparts[1].strip()) if len(bparts) > 1 else msb
                fnm = re.search(r'\bname\s*:\s*"([^"]+)"', fobj)
                fname = fnm.group(1) if fnm else (rname if fi == 0 else f"FIELD_{fi}")
                fswm = re.search(r'\bswaccess\s*:\s*"([^"]+)"', fobj)
                fhwm = re.search(r'\bhwaccess\s*:\s*"([^"]+)"', fobj)
                fdm = re.search(r'\bdesc\s*:\s*"([^"]*)"', fobj)
                frm = re.search(r'\bresval\s*:\s*"?([0-9A-Za-z_]+)"?', fobj)
                reg.fields.append(TrField(
                    name=fname, msb=msb, lsb=lsb,
                    access=sw_map.get((fswm.group(1) if fswm else reg_sw).lower(), "rw"),
                    hw=hw_map.get((fhwm.group(1) if fhwm else reg_hw).lower(), "r"),
                    reset=_parse_int(frm.group(1)) if frm else 0,
                    desc=fdm.group(1) if fdm else "",
                ))
        blk.registers.append(reg)
    return blk


# -----------------------------------------------------------------------------
# Cameo-Reg (.rfg) Emitter
# -----------------------------------------------------------------------------
def emit_cameo_reg(blk: TrBlock) -> str:
    lines = [
        "@regblock(",
        f'    name        = "{blk.name}",',
        '    version     = "1.0.0",',
        f"    addr_width  = {blk.addr_width},",
        f"    data_width  = {blk.data_width},",
        '    bus         = "direct, axi4_lite",',
        f'    endian      = "{blk.endian}",',
        f'    bit_order   = "{blk.bit_order}",',
        "    auto_health = false",
        ")",
        f"block {blk.name} {{",
    ]
    for e in blk.enums:
        lines.append(f"    enum {e.name} : u{max(1, e.width)} {{")
        for ename, val, edesc in e.entries:
            lines.append(f"        {ename} = {val}" + (f" /// {edesc}" if edesc else ""))
        lines.append("    }")
    for lk in blk.locks:
        if lk.desc:
            lines.append(f"    /// {lk.desc}")
        lines.append(f'    @lock(name = "{lk.name}", offset = 0x{lk.offset:X}, mode = "{lk.mode}")')
    for r in blk.registers:
        if r.desc:
            lines.append(f"    /// {r.desc}")
        attrs = [f"offset = 0x{r.offset:X}"]
        if r.hardening != "none":
            attrs.append(f'hardening = "{r.hardening}"')
        if r.lock:
            attrs.append(f'lock = "{r.lock}"')
        lines.append(f"    @reg({', '.join(attrs)})")
        lines.append(f"    reg {r.name} {{")
        for f in sorted(r.fields, key=lambda x: x.lsb):
            if f.desc:
                lines.append(f"        /// {f.desc}")
            bits = f"[{f.lsb}]" if f.msb == f.lsb else f"[{f.msb}:{f.lsb}]"
            ep = f", enum = {f.enum_type}" if f.enum_type else ""
            lines.append(f"        field {f.name} {bits} : {f.access} = 0x{f.reset:X}, hw = {f.hw}{ep}")
        lines.append("    }")
    lines.append("}")
    return "\n".join(lines) + "\n"


def translate_to_cameo(fmt: str, src: str, name: str = "translated") -> str:
    fmt_l = fmt.lower()
    if fmt_l in ("rdl", "systemrdl", "peakrdl"):
        blk = parse_systemrdl(src)
    elif fmt_l in ("toml", "hdl-registers", "hdl_registers"):
        blk = parse_hdl_registers_toml(src, name)
    elif fmt_l in ("hjson", "opentitan", "reggen"):
        blk = parse_opentitan_hjson(src)
    else:
        raise ValueError(f"Unsupported format: {fmt}")
    return emit_cameo_reg(blk)


def main() -> int:
    ap = argparse.ArgumentParser(prog="regforge-translate", description="Translate PeakRDL/SystemRDL, hdl-registers TOML, or OpenTitan Hjson into RegForge Cameo-Reg (.rfg)")
    ap.add_argument("input", help="Input file (.rdl, .toml, .hjson)")
    ap.add_argument("--from", dest="fmt", choices=["peakrdl", "hdl-registers", "opentitan"], help="Override source format")
    ap.add_argument("-o", "--output", help="Output .rfg file (stdout if omitted)")
    args = ap.parse_args()
    p = Path(args.input)
    fmt = args.fmt or {".rdl": "peakrdl", ".toml": "hdl-registers", ".hjson": "opentitan"}.get(p.suffix.lower(), "peakrdl")
    out = translate_to_cameo(fmt, p.read_text(encoding="utf-8"), p.stem)
    if args.output:
        Path(args.output).write_text(out, encoding="utf-8")
    else:
        print(out)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
