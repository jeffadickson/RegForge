"""Exercise the actual Python client manifest API against shared exact vectors."""
import sys
from pathlib import Path
from regforge_hse.regmap import RegMapManifest

manifest = RegMapManifest.load(sys.argv[1])
rows = Path(__file__).with_name("vectors.txt").read_text(encoding="utf-8").splitlines()
if len(rows) != 27:
    raise ValueError("Incomplete numeric corpus")
for row in rows:
    register, value, code, physical = row.split()
    field = manifest.get_register(register).get_field("CODE")
    result = field.physical_to_raw(float(value)), field.raw_to_physical(int(code))
    if result != (int(code), float(physical)):
        raise AssertionError((row, result))
print(f"{len(rows)} Python vectors passed")
