"""Composable RFGP Transport Decorators for Python Ground Support (HSE/GSE).

Stack decorators cleanly around any transport (Serial, TCP, or InMemorySim):
    transport = MetricsTransport(RetryTransport(LoggingTransport(inner, log_fn), max_retries=3))
"""

from __future__ import annotations
import time
from typing import Callable

from .protocol import RfgpStatus, decode_frame


class RetryTransport:
    """Automatically retries RFGP exchanges on transient CRC errors or timeouts."""

    def __init__(self, inner, max_retries: int = 3):
        self._inner = inner
        self.max_retries = max_retries
        self.retry_count = 0

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        last_err: Exception | None = None
        for attempt in range(self.max_retries + 1):
            try:
                rx = self._inner.exchange_frame(tx_frame)
                frame = decode_frame(rx)
                if frame.payload and frame.payload[0] == RfgpStatus.ERR_CRC and attempt < self.max_retries:
                    self.retry_count += 1
                    continue
                return rx
            except (TimeoutError, ValueError) as exc:
                last_err = exc
                if attempt < self.max_retries:
                    self.retry_count += 1
                    continue
                raise
        raise last_err or RuntimeError("RFGP retry limit exceeded")

    def close(self) -> None:
        self._inner.close()


class MetricsTransport:
    """Collects TX/RX frame counts, bytes transferred, and round-trip latency telemetry."""

    def __init__(self, inner):
        self._inner = inner
        self.frame_count = 0
        self.tx_bytes = 0
        self.rx_bytes = 0
        self.total_latency_ms = 0.0

    @property
    def avg_latency_ms(self) -> float:
        return 0.0 if self.frame_count == 0 else self.total_latency_ms / self.frame_count

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        t0 = time.perf_counter()
        rx = self._inner.exchange_frame(tx_frame)
        self.total_latency_ms += (time.perf_counter() - t0) * 1000.0
        self.frame_count += 1
        self.tx_bytes += len(tx_frame)
        self.rx_bytes += len(rx)
        return rx

    def close(self) -> None:
        self._inner.close()


class LoggingTransport:
    """Invokes a callback(tx_bytes, rx_bytes, latency_ms) on every RFGP frame."""

    def __init__(self, inner, callback: Callable[[bytes, bytes, float], None]):
        self._inner = inner
        self._callback = callback

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        t0 = time.perf_counter()
        rx = self._inner.exchange_frame(tx_frame)
        self._callback(tx_frame, rx, (time.perf_counter() - t0) * 1000.0)
        return rx

    def close(self) -> None:
        self._inner.close()


class FaultInjectTransport:
    """Deterministically corrupts CRC on the first N frames to test RetryTransport resilience."""

    def __init__(self, inner, corrupt_first_n: int = 1):
        self._inner = inner
        self._remaining = corrupt_first_n
        self.injected_faults = 0

    def exchange_frame(self, tx_frame: bytes) -> bytes:
        if self._remaining > 0:
            self._remaining -= 1
            self.injected_faults += 1
            bad = bytearray(tx_frame)
            bad[-1] ^= 0xFF
            return self._inner.exchange_frame(bytes(bad))
        return self._inner.exchange_frame(tx_frame)

    def close(self) -> None:
        self._inner.close()
