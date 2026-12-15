"""Verify RFGP logical words and lane strobes against an independent byte oracle."""

from itertools import product
from binascii import crc_hqx
import json
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from regforge_hse.client import RegForgeDevice
from regforge_hse.protocol import RfgpCommand, RfgpStatus, decode_frame, encode_frame
from regforge_hse.regmap import RegMapManifest
from regforge_hse.transport import InMemorySimTransport


def manifest(width, endian, bus_endian, bit_order):
    # Manifest bit positions have already been normalized by the compiler.
    mask = (1 << width) - 1
    reset = 0x817263544536271A & mask
    fields = [
        dict(name="LOW", lsb=0, msb=3, width=4, mask=15, reset_value=10),
        dict(name="HIGH", lsb=4, msb=width - 1, width=width - 4,
             mask=mask ^ 15, reset_value=reset >> 4),
    ]
    return RegMapManifest.from_json(json.dumps(dict(
        name="lanes", schema_hash_u32=0xABCD0123, addr_width=8,
        data_width=width, byte_width=width // 8, endian=endian,
        bus_endian=bus_endian, bit_order=bit_order,
        registers=[dict(name="DATA", offset=0, reset_value=reset, fields=fields)])))


class Capture(InMemorySimTransport):
    """Record literal protocol bytes so matching encoder/decoder bugs cannot cancel."""

    def exchange_frame(self, request):
        self.request = request
        self.response = super().exchange_frame(request)
        return self.response


class EndianTests(unittest.TestCase):
    def test_upper_half_write_requires_both_strobes(self):
        # RF-BUS-W1C. Probe each pairing, including non-corresponding upper
        # and lower strobes. The high byte holds W1C events, the low byte RW.
        model = RegMapManifest.from_json("""
            {"name":"events","schema_hash_u32":1,"endian":"big","bus_endian":"little",
             "registers":[{"name":"DATA","offset":0,"write_mask":"upperhalf","reset_value":65535,
               "fields":[{"name":"DATA","lsb":0,"msb":7,"width":8,"mask":255},
                         {"name":"EVENTS","lsb":8,"msb":15,"width":8,"mask":65280,"access":"w1c"}]}]}
            """)
        for strobe in range(16):
            with self.subTest(strobe=strobe):
                dev = RegForgeDevice(model, InMemorySimTransport(model))
                dev.write_raw(0, 0xC35AFF00, strobe)
                low = 0xA5 if strobe & 5 == 5 else 0xFF
                high = 0x3C if strobe & 10 == 10 else 0xFF
                self.assertEqual(dev.read_raw(0), (high << 8) | low)

    def test_rfgp_matrix(self):
        orders = ("little", "big")
        for width, endian, bus, bits in product(
                (8, 16, 24, 32, 64), orders, orders, ("lsb0", "msb0")):
            with self.subTest(width=width, endian=endian, bus=bus, bits=bits):
                model = manifest(width, endian, bus, bits)
                sim = Capture(model)
                device = RegForgeDevice(model, sim)
                ping = device.ping()
                size = width // 8
                self.assertEqual(ping.data_bytes, size)
                self.assertEqual(ping.flags, int(endian == "big") | (2 if bus == "big" else 0)
                                 | (4 if bits == "msb0" else 0))
                self.assertTrue(ping.matches_manifest)

                # Model bytes by logical significance. Only the UART bridge faces
                # bus_endian. RFGP encodes its words in logical endian order.
                def packet(data):
                    return bytes(data if endian == "little" else data[::-1])

                state = bytearray.fromhex("1A 27 36 45 54 63 72 81")[:size]
                data = device.regs.DATA
                self.assertEqual(data.LOW.read(), 10)
                self.assertEqual(sim.response[7:-2], b"\x00" + packet(state))
                self.assertEqual(data.HIGH.read(), int.from_bytes(state, "little") >> 4)
                data.LOW.write(5)
                self.assertEqual(sim.request[4], RfgpCommand.RMW_REG)
                mask = bytes([15]) + bytes(size - 1)
                value = bytes([5]) + bytes(size - 1)
                self.assertEqual(sim.request[7:-2], bytes(4) + packet(mask) + packet(value))
                state[0] = 0x15
                self.assertEqual(sim.response[7:-2], b"\x00" + packet(state))

                # Exercise all single-lane enables, plus a no-op. A one-byte
                # register has no nonempty proper subset of enabled lanes.
                new = bytes.fromhex("AC B3 C7 D1 E9 FA 08 19")[:size]
                for strobe in [0] + [1 << lane for lane in range(size)]:
                    device.write_raw(0, int.from_bytes(new, "little"), strobe)
                    self.assertEqual(sim.request[4], RfgpCommand.WRITE_REG)
                    self.assertEqual(sim.request[7:-2], bytes(4) + bytes([strobe]) + packet(new))
                    if strobe:
                        lane = strobe.bit_length() - 1
                        state[lane] = new[lane]
                    self.assertEqual(data.read(), int.from_bytes(state, "little"))
                    self.assertEqual(sim.response[7:-2], b"\x00" + packet(state))

                self.assertEqual(device.burst_read(0, 2, increment=False),
                                 [int.from_bytes(new, "little")] * 2)
                self.assertEqual(sim.response[7:-2], b"\x00" + packet(new) * 2)

    def test_faulted_addresses_preserve_the_valid_word(self):
        model = manifest(24, "big", "little", "msb0")
        device = RegForgeDevice(model, InMemorySimTransport(model))
        for operation in (lambda: device.read_raw(1), lambda: device.write_raw(1, 0),
                          lambda: device.rmw_raw(1, 0xFFFFFF, 0)):
            with self.assertRaisesRegex(RuntimeError, "ERR_BUS_FAULT"):
                operation()
            self.assertEqual(device.read_raw(0), 0x36271A)
        self.assertEqual(device.read_health().bus_errors, 3)

    def test_bad_crc_does_not_commit_a_write(self):
        model = manifest(24, "big", "little", "msb0")
        sim = InMemorySimTransport(model)
        request = encode_frame(37, RfgpCommand.WRITE_REG, bytes(4) + b"\x07\xA5\xB6\xC7")
        for bit in range(16):
            corrupt = bytearray(request)
            corrupt[-1 - bit // 8] ^= 1 << (bit % 8)
            error = decode_frame(sim.exchange_frame(bytes(corrupt)))
            self.assertEqual(error.seq, 37)
            self.assertEqual(error.payload, bytes([RfgpStatus.ERR_CRC]))
        self.assertEqual(RegForgeDevice(model, sim).read_raw(0), 0x36271A)

    def test_reject_wrong_command_length_before_bus_activity(self):
        model = manifest(24, "big", "little", "msb0")
        sim = InMemorySimTransport(model)
        device = RegForgeDevice(model, sim)
        for cmd, payload in (
            (RfgpCommand.PING, b""), (RfgpCommand.HEALTH, b""),
            (RfgpCommand.READ_REG, bytes(4)),
            (RfgpCommand.WRITE_REG, bytes(4) + b"\x07\xA5\xB6\xC7"),
            (RfgpCommand.RMW_REG, bytes(4) + b"\xff\xff\xff\xA5\xB6\xC7"),
            (RfgpCommand.BURST_READ, bytes(4) + b"\x02\x00"),
        ):
            invalid = [payload[:length] for length in range(len(payload))]
            invalid.append(payload + b"\x00")
            if cmd == RfgpCommand.BURST_READ:
                invalid.append(bytes(6))
            for bad in invalid:
                with self.subTest(command=cmd, payload=bad):
                    reply = decode_frame(sim.exchange_frame(encode_frame(37, cmd, bad)))
                    self.assertEqual(reply.payload, bytes([RfgpStatus.ERR_BAD_LEN]))
                    self.assertEqual(device.read_raw(0), 0x36271A)

    def test_simulator_does_not_execute_response_or_other_version(self):
        model = manifest(24, "big", "little", "msb0")
        sim = InMemorySimTransport(model)
        for flags in (0x81, 2, 0x41):
            request = bytearray(encode_frame(1, RfgpCommand.WRITE_REG, bytes(4) + b"\x07\xA5\xB6\xC7"))
            request[2] = flags
            request[-2:] = crc_hqx(request[2:-2], 0xFFFF).to_bytes(2, "big")
            reply = decode_frame(sim.exchange_frame(bytes(request)))
            self.assertEqual(reply.payload, bytes([RfgpStatus.ERR_BAD_CMD]))
            self.assertEqual(RegForgeDevice(model, sim).read_raw(0), 0x36271A)

    def test_client_rejects_wrong_response_identity_and_payload_length(self):
        model = manifest(24, "big", "little", "msb0")

        class Reply:
            def __init__(self, frame):
                self.frame = frame

            def exchange_frame(self, request):
                return self.frame

        for command, required, call in (
            (RfgpCommand.PING, 8, lambda d: d.ping()),
            (RfgpCommand.HEALTH, 9, lambda d: d.read_health()),
            (RfgpCommand.READ_REG, 4, lambda d: d.read_raw(0)),
            (RfgpCommand.WRITE_REG, 1, lambda d: d.write_raw(0, 1)),
            (RfgpCommand.RMW_REG, 4, lambda d: d.rmw_raw(0, 15, 5)),
            (RfgpCommand.BURST_READ, 7, lambda d: d.burst_read(0, 2)),
        ):
            wrong = RfgpCommand.PING if command != RfgpCommand.PING else RfgpCommand.READ_REG
            invalid = [encode_frame(1, command, bytes(length), True)
                       for length in range(required + 2) if length != required]
            invalid.extend((encode_frame(1, wrong, bytes(required), True),
                            encode_frame(1, command, bytes(required), False),
                            encode_frame(2, command, bytes(required), True)))
            for frame in invalid:
                with self.subTest(command=command, reply=frame), self.assertRaises(RuntimeError):
                    call(RegForgeDevice(model, Reply(frame)))
        for count in (-1, 0, 256):
            with self.assertRaises(ValueError):
                RegForgeDevice(model, Reply(b"")).burst_read(0, count)

    def test_frame_length_does_not_wrap_or_discard_trailing_data(self):
        frame = encode_frame(1, RfgpCommand.BURST_READ, bytes(65535))
        self.assertEqual(len(decode_frame(frame).payload), 65535)
        with self.assertRaises(ValueError):
            encode_frame(1, RfgpCommand.BURST_READ, bytes(65536))
        with self.assertRaises(ValueError):
            decode_frame(frame + b"\x00")

    def test_unknown_command_echoes_opcode_without_attempting_dispatch(self):
        sim = InMemorySimTransport(manifest(24, "little", "big", "lsb0"))
        frame = encode_frame(19, 0xEB, b"")
        self.assertEqual(sim.exchange_frame(frame),
                         encode_frame(19, 0xEB, bytes([RfgpStatus.ERR_BAD_CMD]), True))
        bad_crc = frame[:-1] + bytes([frame[-1] ^ 1])
        self.assertEqual(sim.exchange_frame(bad_crc),
                         encode_frame(19, 0xEB, bytes([RfgpStatus.ERR_CRC]), True))
