"""RegForge Auto-Generated Amaranth / nMigen HDL Wrapper for `minimal_gpio`.
Schema Hash: 0xC2D95A5F | Data Width: 32 | Addr Width: 8
"""
from __future__ import annotations

try:
    from amaranth import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal
except ImportError:  # Fallback for legacy nMigen installations
    from nmigen import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal  # type: ignore


class MinimalGpioRegs:
    """Compile-time register map constants for Amaranth/nMigen testbenches & SoCs."""
    MAGIC_ID    = 0x52464731
    SCHEMA_HASH = 0xC2D95A5F
    ADDR_WIDTH  = 8
    DATA_WIDTH  = 32
    BYTE_WIDTH  = 4
    ADDR_GPIO_OUT = 0x0
    ADDR_GPIO_DIR = 0x4
    ADDR_GPIO_IN = 0x8
    ADDR_PWM_CFG = 0xC


class MinimalGpioRegBlock(Elaboratable):
    """Typed Amaranth/nMigen BlackBox Elaboratable wrapping `minimal_gpio_regblock.sv`."""

    def __init__(self) -> None:
        self.req_valid         = Signal()
        self.req_ready         = Signal()
        self.req_write         = Signal()
        self.req_addr          = Signal(8)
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
        m.submodules.minimal_gpio_inst = Instance(
            "minimal_gpio_regblock",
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
