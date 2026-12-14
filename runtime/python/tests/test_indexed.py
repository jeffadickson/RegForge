"""Exercise nonzero selector shifts and reserved indices in the packet model."""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from regforge_hse.client import RegForgeDevice
from regforge_hse.regmap import RegMapManifest
from regforge_hse.transport import InMemorySimTransport


import json


class IndexedTests(unittest.TestCase):
    def test_portal(self):
        def word(name, address, shift=0, width=16):
            return dict(name=name, offset=address, fields=[dict(
                name="VALUE", width=width, lsb=shift, msb=shift+width-1,
                mask=((1 << width) - 1) << shift)])

        route = dict(source="SEL", offset=0, mask=48, shift=4, start=32, stride=8, count=3)
        words = [word("SEL", 0, 4, 2), dict(word("PORT", 4), indirect=route)]
        words.extend(word(f"CH{i}", 32 + i * 8) for i in range(3))
        model = RegMapManifest.from_json(json.dumps(dict(name="test", schema_hash_u32=1, registers=words)))
        dev = RegForgeDevice(model, InMemorySimTransport(model))
        for i in range(3):
            dev.write_indexed("PORT", i, 10 + i)
            self.assertEqual(dev.read_raw(0), 16 * i)
            self.assertEqual(dev.read_raw(32 + i * 8), 10 + i)
        dev.write_raw(0, 48)
        with self.assertRaises(RuntimeError):
            dev.read_raw(4)
        with self.assertRaises(RuntimeError):
            dev.write_raw(4, 0)
        with self.assertRaises(IndexError):
            dev.read_indexed("PORT", -1)
        self.assertEqual(dev.read_raw(0), 48)
        for i in range(3):
            self.assertEqual(dev.read_indexed("PORT", i), 10 + i)
