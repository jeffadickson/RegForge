"""Alias parity against the same generated maps as the hardware fixtures."""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from regforge_hse.client import RegForgeDevice
from regforge_hse.regmap import RegMapManifest
from regforge_hse.transport import InMemorySimTransport


class AliasTests(unittest.TestCase):
    def test_address_views_share_lock_and_storage(self):
        output = Path(__file__).resolve().parents[3] / "examples" / "output" / "startracker_g4"
        model = RegMapManifest.load(output / "config" / "startracker_g4.regmap.json")
        dev = RegForgeDevice(model, InMemorySimTransport(model))
        target = model.get_register("ADCS_MODE_CTRL")
        alias = model.get_register("MODE_ALIAS")
        self.assertEqual(alias.alias_of, target.name)
        self.assertEqual(alias.lock, target.lock)
        for source, other, value in [(alias, target, 1), (target, alias, 2)]:
            dev.write_register(source.name, value, auto_unlock=True)
            self.assertEqual(dev.read_raw(other.offset), value)
            with self.assertRaises(RuntimeError):
                dev.write_raw(other.offset, 0)
            self.assertEqual(dev.read_raw(source.offset), value)
