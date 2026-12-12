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

    def test_transport_decorators_retry_metrics_logging_and_scrub(self):
        from regforge_hse import FaultInjectTransport, LoggingTransport, MetricsTransport, RetryTransport, pack_word, unpack_word

        # Endian word packing for 1, 2, 3 (24-bit), 4, 8 bytes
        for bw in (1, 2, 3, 4, 8):
            val = 0x0123456789ABCDEF & ((1 << (bw * 8)) - 1)
            for be in (False, True):
                self.assertEqual(unpack_word(pack_word(val, bw, be), be), val)

        logged = []
        sim = InMemorySimTransport(self.manifest)
        fault = FaultInjectTransport(sim, corrupt_first_n=2)
        log_t = LoggingTransport(fault, lambda tx, rx, ms: logged.append((len(tx), len(rx))))
        retry_t = RetryTransport(log_t, max_retries=4)
        met_t = MetricsTransport(retry_t)
        dev = RegForgeDevice(self.manifest, met_t)

        ping = dev.ping()
        self.assertTrue(ping.matches_manifest)
        self.assertEqual(fault.injected_faults, 2)
        self.assertEqual(retry_t.retry_count, 2)
        self.assertEqual(len(logged), 3)
        self.assertEqual(met_t.frame_count, 1)

        snap = dev.dump_all()
        dev.trigger_ecc_scrub()
        self.assertEqual(dev.diff_snapshot(snap), {})

    def test_startracker_g4_e2e_mission_console(self):
        st_json = self.repo_root / "examples" / "output" / "startracker_g4" / "config" / "startracker_g4.regmap.json"
        if not st_json.exists():
            self.skipTest("startracker_g4 example output not generated yet")
        sys.path.insert(0, str(self.repo_root / "examples" / "startracker_e2e_demo"))
        import gse_mission_console
        summary = gse_mission_console.run_mission_console()
        self.assertEqual(summary["retries_recovered"], 2)
        self.assertGreater(summary["frames"], 5)

    def test_physical_unit_dac_conversions_unipolar_bipolar_and_clamping(self):
        pa_json = self.repo_root / "examples" / "output" / "phased_array_dsp" / "config" / "phased_array_dsp.regmap.json"
        if not pa_json.exists():
            self.skipTest("phased_array_dsp example output not generated yet")
        pa_manifest = RegMapManifest.load(pa_json)
        dev = RegForgeDevice(pa_manifest, InMemorySimTransport(pa_manifest))

        # Unipolar 12-bit DAC (0.0V..3.3V) using unit-suffixed write_mV / read_V & dimensional safety!
        dev.regs.DAC_CTRL.VBIAS.write_mV(1650.0)
        self.assertAlmostEqual(dev.regs.DAC_CTRL.VBIAS.read_V(), 1.65, delta=0.002)
        self.assertAlmostEqual(dev.regs.DAC_CTRL.VBIAS.read_mV(), 1650.0, delta=2.0)
        with self.assertRaises(ValueError):
            dev.regs.DAC_CTRL.VBIAS.write_A(1.0)  # Dimensional mismatch rejected!
        # Over-range clamps cleanly to 0xFFF (3.3V) instead of wrapping!
        dev.regs.DAC_CTRL.VBIAS.write_V(99.0)
        self.assertEqual(dev.regs.DAC_CTRL.VBIAS.read(), 0xFFF)

        # Bipolar 16-bit signed DAC (-10.0V..+10.0V)
        dev.regs.DAC_CTRL.VSTEER.write_V(-5.0)
        self.assertAlmostEqual(dev.regs.DAC_CTRL.VSTEER.read_V(), -5.0, delta=0.01)
        dev.regs.DAC_CTRL.VSTEER.write_V(-99.0)
        self.assertEqual(dev.regs.DAC_CTRL.VSTEER.read(), 0x8000)

        # Non-linear piecewise-linear NTC thermistor LUT (-40..125 C)
        dev.regs.TEMP_SNS.PA_TEMP.write(1536)
        self.assertAlmostEqual(dev.regs.TEMP_SNS.PA_TEMP.read_C(), 12.5, delta=0.1)
        dev.regs.TEMP_SNS.PA_TEMP.write_C(75.0)
        self.assertAlmostEqual(dev.regs.TEMP_SNS.PA_TEMP.read_C(), 75.0, delta=0.2)


if __name__ == "__main__":
    unittest.main()
