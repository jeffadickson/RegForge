"""Command-line HSE tool for Python ground support."""

from __future__ import annotations
import argparse
from .client import RegForgeDevice
from .regmap import RegMapManifest
from .transport import InMemorySimTransport, SerialRfgpTransport, TcpRfgpTransport


def main() -> int:
    p = argparse.ArgumentParser(prog="regforge-hse", description="RegForge Python Ground Support Equipment CLI")
    p.add_argument("regmap", help="Path to .regmap.json manifest")
    p.add_argument("--serial", help="Serial port (e.g. COM5 or /dev/ttyUSB0)")
    p.add_argument("--baud", type=int, default=115200)
    p.add_argument("--tcp", help="TCP host:port bridge")
    p.add_argument("--ping", action="store_true")
    p.add_argument("--health", action="store_true")
    p.add_argument("--dump", action="store_true")
    args = p.parse_args()

    manifest = RegMapManifest.load(args.regmap)
    if args.serial:
        transport = SerialRfgpTransport(args.serial, args.baud)
    elif args.tcp:
        host, port = args.tcp.split(":")
        transport = TcpRfgpTransport(host, int(port))
    else:
        transport = InMemorySimTransport(manifest)

    dev = RegForgeDevice(manifest, transport)
    if args.ping or not (args.health or args.dump):
        info = dev.ping()
        print(f"PING: proto=v{info.proto_ver} hash=0x{info.schema_hash:08X} matches={info.matches_manifest}")
    if args.health or not (args.ping or args.dump):
        h = dev.read_health()
        print(f"HEALTH: healthy={h.is_healthy} parity={h.parity_errors} sbe={h.secded_sbe} dbe={h.secded_dbe} tmr={h.tmr_mismatches}")
    if args.dump:
        for name, val in dev.dump_all().items():
            print(f"  {name:24s} = 0x{val:08X}")
    transport.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
