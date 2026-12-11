"""Comprehensive Python HSE/GSE test suite for regforge_hse."""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from regforge_hse import (
    InMemorySimTransport,
    RegForgeDevice,
    RegMapManifest,
    RfgpCommand,
    RfgpStatus,
    crc16_ccitt,
    decode_frame,
    encode_frame,
)


class TestRegForgeHse(unittest.TestCase):
    def setUp(self):
        self.repo_root = Path(__file__).resolve().parents[3]
        self.manifest_path = self.repo_root / "examples" / "output" / "spacecraft_ctrl" / "config" / "spacecraft_ctrl.regmap.json"
        if not self.manifest_path.exists():
            self.skipTest(f"Generated example manifest not yet created: {self.manifest_path}")
        self.manifest = RegMapManifest.load(self.manifest_path)
        self.transport = InMemorySimTransport(self.manifest)
        self.dev = RegForgeDevice(self.manifest, self.transport)

    def test_crc16_known_vector(self):
        # Standard CRC-16/CCITT-FALSE check value for ASCII "123456789" is 0x29B1
        self.assertEqual(crc16_ccitt(b"123456789"), 0x29B1)

    def test_ping_matches_schema_hash(self):
        info = self.dev.ping()
        self.assertTrue(info.matches_manifest)
        self.assertEqual(info.schema_hash, self.manifest.schema_hash)
        self.assertEqual(info.data_bytes, 4)

    def test_lock_sequence_and_auto_relock(self):
        with self.assertRaises(RuntimeError):
            self.dev.regs.FLIGHT_CTRL.write(0x0000_2005, auto_unlock=False)

        self.dev.regs.FLIGHT_CTRL.write(0x0000_2005, auto_unlock=True)
        self.assertEqual(self.dev.regs.FLIGHT_CTRL.read(), 0x0000_2005)
        self.assertEqual(self.dev.regs.FLIGHT_CTRL.MODE.read(), 2)

        # Auto-relock blocks immediate second write
        with self.assertRaises(RuntimeError):
            self.dev.regs.FLIGHT_CTRL.write(0x0000_0001, auto_unlock=False)

    def test_atomic_upper_half_write_mask_and_fields(self):
        self.assertEqual(self.dev.regs.GPIO_ATOMIC.read(), 0x530)
        self.dev.regs.GPIO_ATOMIC.HEATERS.write(0xC)
        self.assertEqual(self.dev.regs.GPIO_ATOMIC.HEATERS.read(), 0xC)
        self.assertEqual(self.dev.regs.GPIO_ATOMIC.PWR_RAILS.read(), 0x3)
        self.assertEqual(self.dev.regs.GPIO_ATOMIC.LEDS.read(), 0x5)

    def test_shadowed_dual_write_and_burst(self):
        self.dev.regs.PYRO_ARM.write(0x0001_CAFE)
        self.assertEqual(self.dev.regs.PYRO_ARM.read(), 0x0001_CAFE)

        vals = self.dev.burst_read(0x040, 4, increment=True)
        self.assertEqual(vals, [0xFE00_0100] * 4)

    def test_corrupted_crc_rejected(self):
        bad = bytearray(encode_frame(5, RfgpCommand.PING))
        bad[-1] ^= 0xFF
        resp = decode_frame(self.transport.exchange_frame(bytes(bad)))
        self.assertEqual(resp.payload[0], RfgpStatus.ERR_CRC)

    def test_send_multi_register_mailbox_group(self):
        self.dev.send_mailbox_group("RF_PACKET", {"RF_PKT_HDR": 0x0401, "RF_PKT_DATA": 0xCAFEBABE, "RF_PKT_COMMIT": 0x0007})
        self.assertEqual(self.dev.regs.RF_PKT_HDR.read(), 0x0401)
        self.assertEqual(self.dev.regs.RF_PKT_DATA.read(), 0xCAFEBABE)
        self.assertEqual(self.dev.regs.RF_PKT_COMMIT.read(), 0x0007)

    def test_python_top3_translators(self):
        from regforge_hse.translators import translate_to_cameo
        tdir = self.repo_root / "examples" / "translators"
        rdl_rfg = translate_to_cameo("peakrdl", (tdir / "peakrdl_spi.rdl").read_text(encoding="utf-8"))
        self.assertIn("block peakrdl_spi", rdl_rfg)
        self.assertIn('hardening = "parity_even"', rdl_rfg)

        toml_rfg = translate_to_cameo("hdl-registers", (tdir / "hdl_registers_dma.toml").read_text(encoding="utf-8"), "hdl_registers_dma")
        self.assertIn("block hdl_registers_dma", toml_rfg)
        self.assertIn("enum ConfigBurstModeEnum", toml_rfg)

        ot_rfg = translate_to_cameo("opentitan", (tdir / "opentitan_aes.hjson").read_text(encoding="utf-8"))
        self.assertIn("block opentitan_crypto", ot_rfg)
        self.assertIn('@lock(name = "CTRL_REGWEN"', ot_rfg)
        self.assertIn('hardening = "shadow"', ot_rfg)


if __name__ == "__main__":
    unittest.main()
