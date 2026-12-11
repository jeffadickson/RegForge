"""StarTracker-G4 Ground Support Equipment (GSE) End-to-End Mission Console.

Demonstrates adapting RegForge Python HSE with composable Transport Decorators:
    MetricsTransport -> RetryTransport -> LoggingTransport -> FaultInjectTransport -> InMemorySimTransport
"""

from __future__ import annotations
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "runtime" / "python"))

from regforge_hse import (
    FaultInjectTransport,
    InMemorySimTransport,
    LoggingTransport,
    MetricsTransport,
    RegForgeDevice,
    RegMapManifest,
    RetryTransport,
)


def run_mission_console() -> dict:
    manifest_path = ROOT / "examples" / "output" / "startracker_g4" / "config" / "startracker_g4.regmap.json"
    manifest = RegMapManifest.load(manifest_path)

    log_entries: list[tuple[int, int, float]] = []
    sim = InMemorySimTransport(manifest)
    # Inject 2 transient UART CRC corruptions to prove RetryTransport recovers seamlessly!
    faulty = FaultInjectTransport(sim, corrupt_first_n=2)
    logged = LoggingTransport(faulty, lambda tx, rx, ms: log_entries.append((len(tx), len(rx), ms)))
    retried = RetryTransport(logged, max_retries=4)
    metrics = MetricsTransport(retried)

    dev = RegForgeDevice(manifest, metrics)

    # 1. PING & Bitstream Schema Hash Verification (automatically retries past 2 injected CRC faults!)
    ping = dev.ping()
    assert ping.matches_manifest, "FPGA schema hash mismatch!"
    assert faulty.injected_faults == 2
    assert retried.retry_count == 2

    # 2. Power on camera & reaction wheels via single-write atomic upper-half write mask
    dev.regs.POWER_SWITCHES.CAM_PWR.write(1)
    dev.regs.POWER_SWITCHES.RW_PWR.write(7)
    assert dev.regs.POWER_SWITCHES.CAM_PWR.read() == 1
    assert dev.regs.POWER_SWITCHES.RW_PWR.read() == 7

    # 3. Execute 3-byte ADCS_SAFE_LOCK ("STA") and engage STAR_LOCK attitude mode
    dev.regs.ADCS_MODE_CTRL.write((3 << 1) | 1 | (1 << 5), auto_unlock=True)
    assert dev.regs.ADCS_MODE_CTRL.MODE.read() == 3

    # 4. Launch 96-bit atomic CDC slew maneuver across SLEW_TARGET mailbox
    dev.send_mailbox_group("SLEW_TARGET", {"TARGET_RA": 101287155, "TARGET_DEC": 16716116, "TARGET_COMMIT": (7 << 16) | 1200})
    assert dev.regs.TARGET_RA.read() == 101287155

    # 5. Snapshot -> Trigger ECC Scrub -> Verify Health
    snap = dev.dump_all()
    dev.trigger_ecc_scrub()
    health = dev.read_health()
    assert health.is_healthy
    assert dev.diff_snapshot(snap) == {}

    summary = {
        "schema_hash": f"0x{ping.schema_hash:08X}",
        "frames": metrics.frame_count,
        "retries_recovered": retried.retry_count,
        "tx_bytes": metrics.tx_bytes,
        "rx_bytes": metrics.rx_bytes,
        "logged_packets": len(log_entries),
    }
    print(f"StarTracker-G4 Python GSE Mission Console PASSED: {summary}")
    return summary


if __name__ == "__main__":
    run_mission_console()
