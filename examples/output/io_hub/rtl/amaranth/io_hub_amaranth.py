"""RegForge Auto-Generated Amaranth / nMigen HDL Wrapper for `io_hub`.
Schema Hash: 0x63F717C3 | Data Width: 32 | Addr Width: 10
"""
from __future__ import annotations

try:
    from amaranth import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal
except ImportError:  # Fallback for legacy nMigen installations
    from nmigen import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal  # type: ignore


class IoHubRegs:
    """Compile-time register map constants for Amaranth/nMigen testbenches & SoCs."""
    MAGIC_ID    = 0x52464731
    SCHEMA_HASH = 0x63F717C3
    ADDR_WIDTH  = 10
    DATA_WIDTH  = 32
    BYTE_WIDTH  = 4
    ADDR_HUB_CTRL = 0x0
    ADDR_CMD_FIFO = 0x4
    ADDR_RESP_FIFO = 0x8
    ADDR_STREAM_FIFO = 0xC
    ADDR_WAVE_RAM = 0x40
    ADDR_PKT_COUNTER = 0x80
    ADDR_HUB_CTRL_ALIAS = 0x84
    ADDR_AES_KEY_128_W0 = 0x90
    ADDR_AES_KEY_128_W1 = 0x94
    ADDR_AES_KEY_128_W2 = 0x98
    ADDR_AES_KEY_128_W3 = 0x9C
    ADDR_RF_MAGIC_ID = 0x100
    ADDR_RF_SCHEMA_HASH = 0x104
    ADDR_RF_HEALTH_FLAGS = 0x108
    ADDR_RF_FAULT_ADDR = 0x10C
    ADDR_RF_ERR_COUNTERS = 0x110
    ADDR_RF_SEC_COUNTERS = 0x114
    ADDR_RF_SCRUB_CTRL = 0x118


class IoHubRegBlock(Elaboratable):
    """Typed Amaranth/nMigen BlackBox Elaboratable wrapping `io_hub_regblock.sv`."""

    def __init__(self) -> None:
        self.req_valid         = Signal()
        self.req_ready         = Signal()
        self.req_write         = Signal()
        self.req_addr          = Signal(10)
        self.req_wdata         = Signal(32)
        self.req_wstrb         = Signal(4)
        self.resp_valid        = Signal()
        self.resp_rdata        = Signal(32)
        self.resp_err          = Signal()
        self.irq_fault_o       = Signal()
        self.irq_o             = Signal()
        self.ecc_scrub_pulse_o = Signal()
        self.health_summary_o  = Signal(64)

    def elaborate(self, platform) -> Module:
        m = Module()
        rst_sig = ~ResetSignal("sync")
        m.submodules.io_hub_inst = Instance(
            "io_hub_regblock",
            i_clk=ClockSignal("sync"),
            i_rst_n=rst_sig,
            i_req_valid=self.req_valid,
            o_req_ready=self.req_ready,
            i_req_write=self.req_write,
            i_req_addr=self.req_addr,
            i_req_wdata=self.req_wdata,
            i_req_wstrb=self.req_wstrb,
            o_resp_valid=self.resp_valid,
            o_resp_rdata=self.resp_rdata,
            o_resp_err=self.resp_err,
            o_irq_fault_o=self.irq_fault_o,
            o_irq_o=self.irq_o,
            o_ecc_scrub_pulse_o=self.ecc_scrub_pulse_o,
            o_health_summary_o=self.health_summary_o,
        )
        return m
