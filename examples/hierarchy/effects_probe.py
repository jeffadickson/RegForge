"""Exercise generated Python commands without reading a register or replaying other bits."""
from demo_fields import DEMO

writes = []
def word(address, size, value):
    writes.append((address, size, value))

DEMO.IP.EVENTS.REQUEST.command(word, 1)
DEMO.IP.EVENTS.DONE.command(word, 1)
assert writes == [(0x80000000, 4, 16), (0x80000000, 4, 1)]

for field in (DEMO.IP.EVENTS.REQUEST, DEMO.IP.EVENTS.DONE,
              DEMO.IP.STATUS.ACK, DEMO.IP.STATUS.MODE, DEMO.IP.GUARDED.LEVEL,
              DEMO.IP.PROTECTED.LIMIT):
    try:
        field.write(lambda *_: writes.append(None), 1)
    except PermissionError:
        continue
    raise AssertionError("Ordinary write accepted for a register with side effects")
assert len(writes) == 2
print("Direct commands and blocked writes passed")
