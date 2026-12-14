"""Exercise the generated BENCH routes through the installed HSE package or source tree."""
from pathlib import Path
import sys

from regforge_hse import InMemorySimTransport, SocClient


def verify(index: Path):
    with SocClient.open(index, lambda ep: InMemorySimTransport(ep.manifest)) as bench:
        assert len(bench.endpoints) == 6
        west = bench.read("WEST.ADC1.CONTROL.GAIN")
        assert west == 5
        bench.write("east.adc1.control.gain", 3)
        assert bench.read("EAST.ADC1.CONTROL.GAIN") == 3
        assert bench.read("WEST.ADC1.CONTROL.GAIN") == west
        assert bench.write_physical("CH.DRIVE.LEVEL", 1500, "mV") == 3
        assert bench.read_physical("CH.DRIVE.LEVEL", "V") == 1.5
        assert bench.write_physical("CH.CAL.TRIM", -0.75, "V") == 254
        assert bench.read_physical("CH.CAL.TRIM", "mV") == -1000
        assert bench.write_physical("CH.CAL.CURVE", 3, "V") == 6
        assert bench.read_physical("CH.CAL.CURVE", "V") == 3
        assert bench.write_physical("CH.CAL.CURVE", 100, "V") == 8
        assert bench.read("CH.CAL.TRIM") == 254
        for operation in (lambda: bench.read("CH.STREAM"),
                          lambda: bench.write("CH.CONFIG.RUN", 2),
                          lambda: bench.write("IP.STATUS.MODE", 1),
                          lambda: bench.write("WEST.ADC0.RESULT.VALUE", 1),
                          lambda: bench.read_physical("CH.CAL.TRIM", "A")):
            try:
                operation()
            except ValueError:
                continue
            raise AssertionError("Unsafe operation accepted")


if __name__ == "__main__":
    verify(Path(sys.argv[1]))
