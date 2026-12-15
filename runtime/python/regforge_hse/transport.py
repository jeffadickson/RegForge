"""Transports for Python RegForge HSE: Serial UART, TCP bridge, and Offline Hardware Simulator."""

from __future__ import annotations
import socket
import struct
from typing import Dict, Tuple

from .protocol import (
    PROTO_VER,
    SOF0,
    SOF1,
    RfgpCommand,
    RfgpStatus,
    UnknownCommandError,
    decode_frame,
    encode_frame,
    pack_word,
    unpack_word,
)
from .regmap import RegMapManifest


class SerialRfgpTransport:
    """Hardware Debug UART serial transport (requires optional `pyserial`)."""

    def __init__(self, port: str, baudrate: int = 115200, timeout: float = 1.0):
        import serial  # type: ignore
        self._ser = serial.Serial(port=port, baudrate=baudrate, timeout=timeout)

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        self._ser.write(tx_frame)
        self._ser.flush()
        while True:
            b0 = self._ser.read(1)
            if not b0:
                raise TimeoutError("Timed out awaiting RFGP SOF0 on serial port")
            if b0[0] == SOF0:
                b1 = self._ser.read(1)
                if b1 and b1[0] == SOF1:
                    break
        hdr = self._ser.read(5)
        if len(hdr) != 5:
            raise TimeoutError("Truncated RFGP header on serial port")
        plen = hdr[3] | (hdr[4] << 8)
        rest = self._ser.read(plen + 2)
        if len(rest) != plen + 2:
            raise TimeoutError("Truncated RFGP payload/CRC on serial port")
        return bytes([SOF0, SOF1]) + hdr + rest

    def close(self) -> None:
        self._ser.close()


class TcpRfgpTransport:
    """TCP socket transport (e.g. ser2net, UART-over-TCP, or FPGA simulation server)."""

    def __init__(self, host: str, port: int, timeout: float = 2.0):
        self._sock = socket.create_connection((host, port), timeout=timeout)

    def _read_exact(self, n: int) -> bytes:
        chunks = bytearray()
        while len(chunks) < n:
            part = self._sock.recv(n - len(chunks))
            if not part:
                raise EOFError("TCP peer closed connection")
            chunks.extend(part)
        return bytes(chunks)

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        self._sock.sendall(tx_frame)
        while True:
            b0 = self._read_exact(1)[0]
            if b0 == SOF0:
                if self._read_exact(1)[0] == SOF1:
                    break
        hdr = self._read_exact(5)
        plen = hdr[3] | (hdr[4] << 8)
        rest = self._read_exact(plen + 2)
        return bytes([SOF0, SOF1]) + hdr + rest

    def close(self) -> None:
        self._sock.close()


class InMemorySimTransport:
    """Behavioral RFGP v1 simulator implementing locks, upper-half write masks, shadow regs, and fault telemetry."""

    def __init__(self, manifest: RegMapManifest):
        self.manifest = manifest
        self.regs: Dict[int, int] = {r.offset: r.reset_value for r in manifest.registers if r.indirect is None and r.alias_of is None}
        self.lock_steps: Dict[str, int] = {lk.name.lower(): 0 for lk in manifest.locks}
        self.lock_rst_unlocked: Dict[str, bool] = {lk.name.lower(): True for lk in manifest.locks}
        self.shadows: Dict[int, Tuple[bool, int]] = {}
        self.health_flags = 0
        self.parity_err = 0
        self.sbe_cnt = 0
        self.dbe_cnt = 0
        self.tmr_cnt = 0
        self.lock_err = 0
        self.shadow_err = 0
        self.bus_err = 0
        self.fault_addr = 0

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        try:
            req = decode_frame(tx_frame)
        except UnknownCommandError:
            return encode_frame(tx_frame[3], tx_frame[4], bytes([RfgpStatus.ERR_BAD_CMD]), is_response=True)
        except ValueError:
            seq = tx_frame[3] if len(tx_frame) > 3 else 0
            cmd = tx_frame[4] if len(tx_frame) > 4 else RfgpCommand.PING
            return encode_frame(seq, cmd, bytes([RfgpStatus.ERR_CRC]), is_response=True)

        bw = self.manifest.byte_width
        be = self.manifest.is_big_endian

        # Reject malformed commands before touching registers, locks or shadow
        # stages. A valid frame CRC alone says nothing about command geometry.
        def reject(status: RfgpStatus) -> bytes:
            return encode_frame(req.seq, req.cmd, bytes([status]), is_response=True)

        if req.ver_flags != PROTO_VER:
            return reject(RfgpStatus.ERR_BAD_CMD)
        expected = {
            RfgpCommand.PING: 0, RfgpCommand.HEALTH: 0,
            RfgpCommand.READ_REG: 4, RfgpCommand.WRITE_REG: 5 + bw,
            RfgpCommand.RMW_REG: 4 + 2 * bw, RfgpCommand.BURST_READ: 6,
        }.get(req.cmd)
        if expected is None:
            return reject(RfgpStatus.ERR_BAD_CMD)
        if len(req.payload) != expected or (req.cmd == RfgpCommand.BURST_READ and not req.payload[4]):
            return reject(RfgpStatus.ERR_BAD_LEN)

        if req.cmd == RfgpCommand.PING:
            flags = ((1 if be else 0) | (2 if self.manifest.bus_endian.lower() == "big" else 0)
                     | (4 if self.manifest.bit_order.lower() == "msb0" else 0))
            body = struct.pack("<BBBBI", RfgpStatus.OK, PROTO_VER, bw, flags, self.manifest.schema_hash)
            return encode_frame(req.seq, req.cmd, body, is_response=True)

        if req.cmd == RfgpCommand.HEALTH:
            body = bytes([
                RfgpStatus.OK, self.health_flags, self.parity_err, self.sbe_cnt,
                self.dbe_cnt, self.tmr_cnt, self.lock_err, self.shadow_err, self.bus_err,
            ])
            return encode_frame(req.seq, req.cmd, body, is_response=True)

        if req.cmd == RfgpCommand.READ_REG:
            addr = struct.unpack("<I", req.payload[:4])[0]
            ok, val = self._bus_read(addr)
            st = RfgpStatus.OK if ok else RfgpStatus.ERR_BUS_FAULT
            return encode_frame(req.seq, req.cmd, bytes([st]) + pack_word(val, bw, be), is_response=True)

        if req.cmd == RfgpCommand.WRITE_REG:
            addr = struct.unpack("<I", req.payload[:4])[0]
            wstrb = req.payload[4]
            data = unpack_word(req.payload[5 : 5 + bw], be)
            ok = self._bus_write(addr, data, wstrb)
            st = RfgpStatus.OK if ok else RfgpStatus.ERR_BUS_FAULT
            return encode_frame(req.seq, req.cmd, bytes([st]), is_response=True)

        if req.cmd == RfgpCommand.RMW_REG:
            addr = struct.unpack("<I", req.payload[:4])[0]
            mask = unpack_word(req.payload[4 : 4 + bw], be)
            val = unpack_word(req.payload[4 + bw : 4 + 2 * bw], be)
            r_ok, cur = self._bus_read(addr)
            if not r_ok:
                return encode_frame(req.seq, req.cmd, bytes([RfgpStatus.ERR_BUS_FAULT]), is_response=True)
            nxt = (cur & ~mask) | (val & mask)
            w_ok = self._bus_write(addr, nxt, 0xFF)
            st = RfgpStatus.OK if w_ok else RfgpStatus.ERR_BUS_FAULT
            return encode_frame(req.seq, req.cmd, bytes([st]) + pack_word(nxt, bw, be), is_response=True)

        if req.cmd == RfgpCommand.BURST_READ:
            addr = struct.unpack("<I", req.payload[:4])[0]
            cnt = req.payload[4]
            incr = bool(req.payload[5] & 1)
            out = bytearray([RfgpStatus.OK])
            all_ok = True
            for i in range(cnt):
                ok, val = self._bus_read(addr + (i * bw if incr else 0))
                all_ok &= ok
                out.extend(pack_word(val, bw, be))
            out[0] = RfgpStatus.OK if all_ok else RfgpStatus.ERR_BUS_FAULT
            return encode_frame(req.seq, req.cmd, bytes(out), is_response=True)

        return encode_frame(req.seq, req.cmd, bytes([RfgpStatus.ERR_BAD_CMD]), is_response=True)

    def _find_reg(self, addr: int):
        for r in self.manifest.registers:
            if r.offset == addr:
                if r.indirect:
                    route = r.indirect
                    index = (self.regs[route.offset] & route.mask) >> route.shift
                    if index >= route.count:
                        return None
                    physical = route.start + index * route.stride
                    return next((word for word in self.manifest.registers if word.offset == physical), None)
                return self.manifest.get_register(r.alias_of) if r.alias_of else r
        return None

    def _bus_read(self, addr: int) -> Tuple[bool, int]:
        r = self._find_reg(addr)
        if r is None:
            self.health_flags |= 0x80
            self.bus_err = min(255, self.bus_err + 1)
            self.fault_addr = addr
            return False, 0
        if r.read_when and not r.read_when.allows(self.regs[r.read_when.offset]):
            return False, 0
        if r.name == "RF_HEALTH_FLAGS":
            return True, self.health_flags
        if r.name == "RF_FAULT_ADDR":
            return True, self.fault_addr
        if r.is_lock_register:
            lk = self.manifest.get_lock(r.name)
            if lk.mode.lower() == "lockuntilreset":
                return True, 1 if self.lock_rst_unlocked[lk.name.lower()] else 0
            st = self.lock_steps[lk.name.lower()]
            return True, (st << 1) | (1 if st >= len(lk.keys) else 0)
        # A read through either address cancels the same pending shadow write.
        self.shadows.pop(r.offset, None)
        return True, self.regs.get(r.offset, r.reset_value)

    def _bus_write(self, addr: int, data: int, wstrb: int) -> bool:
        r = self._find_reg(addr)
        if r is None:
            self.health_flags |= 0x80
            self.bus_err = min(255, self.bus_err + 1)
            self.fault_addr = addr
            return False
        if r.write_when and not r.write_when.allows(self.regs[r.write_when.offset]):
            return False
        if r.name in ("RF_MAGIC_ID", "RF_SCHEMA_HASH", "RF_FAULT_ADDR"):
            return False
        if r.name == "RF_HEALTH_FLAGS":
            self.health_flags &= ~(data & 0xFF)
            return True
        if r.is_lock_register:
            lk = self.manifest.get_lock(r.name)
            k = lk.name.lower()
            if lk.mode.lower() == "lockuntilreset":
                if not self.lock_rst_unlocked[k]:
                    self.health_flags |= 0x10
                    self.lock_err = min(255, self.lock_err + 1)
                    return False
                if (data & 1) == 0:
                    self.lock_rst_unlocked[k] = False
                return True
            step = self.lock_steps[k]
            if step < len(lk.keys) and lk.keys[step] == data:
                self.lock_steps[k] = step + 1
                return True
            self.lock_steps[k] = 0
            self.health_flags |= 0x10
            self.lock_err = min(255, self.lock_err + 1)
            return False

        if r.lock:
            lk = self.manifest.get_lock(r.lock)
            k = lk.name.lower()
            unlocked = self.lock_rst_unlocked[k] if lk.mode.lower() == "lockuntilreset" else self.lock_steps[k] >= len(lk.keys)
            if not unlocked:
                self.health_flags |= 0x10
                self.lock_err = min(255, self.lock_err + 1)
                return False
            if lk.mode.lower() == "autorelockafterwrite":
                self.lock_steps[k] = 0

        wmask = 0
        for b in range(self.manifest.byte_width):
            if (wstrb >> b) & 1:
                wmask |= 0xFF << (b * 8)
        if r.uses_upper_half_write_mask:
            half = r.width // 2
            lo_m = (1 << half) - 1
            # A write enable is valid only when its own lane and the paired
            # data lane are both strobed, including write-one-to-clear fields.
            wmask = (wmask & lo_m) & ((data & wmask) >> half)

        # All views reference the same word, including any staged update.
        addr = r.offset
        cur = self.regs.get(addr, r.reset_value)
        nxt = cur
        for f in r.fields:
            if f.access in ("ro", "roconst", "rc", "rs"):
                continue
            fm = f.mask & wmask
            if fm == 0:
                continue
            if f.access == "w1c":
                nxt &= ~(data & fm)
            elif f.access == "w0c":
                nxt &= data | ~fm
            elif f.access == "w0s":
                nxt |= ~data & fm
            elif f.access == "w1s":
                nxt |= (data & fm)
            elif f.access == "w1t":
                nxt ^= (data & fm)
            elif f.access == "w1p":
                pass
            else:
                nxt = (nxt & ~fm) | (data & fm)

        if r.hardening.lower() == "shadow":
            staged, sh_val = self.shadows.get(addr, (False, cur))
            if not staged:
                self.shadows[addr] = (True, nxt)
                return True
            if sh_val == nxt:
                self.regs[addr] = nxt
                self.shadows[addr] = (False, nxt)
                return True
            self.shadows[addr] = (False, cur)
            self.health_flags |= 0x20
            self.shadow_err = min(255, self.shadow_err + 1)
            return False

        self.regs[addr] = nxt
        return True

    def close(self) -> None:
        pass
