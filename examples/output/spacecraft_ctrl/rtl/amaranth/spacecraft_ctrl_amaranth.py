"""RegForge Auto-Generated Amaranth / nMigen HDL Wrapper for `spacecraft_ctrl`.
Schema Hash: 0x70267F44 | Data Width: 32 | Addr Width: 12
"""
from __future__ import annotations

try:
    from amaranth import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal
except ImportError:  # Fallback for legacy nMigen installations
    from nmigen import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal  # type: ignore


class SpacecraftCtrlRegs:
    """Compile-time register map constants for Amaranth/nMigen testbenches & SoCs."""
    MAGIC_ID    = 0x52464731
    SCHEMA_HASH = 0x70267F44
    ADDR_WIDTH  = 12
    DATA_WIDTH  = 32
    BYTE_WIDTH  = 4
    ADDR_FLIGHT_LOCK = 0x0
    ADDR_BOOT_CFG_LOCK = 0x4
    ADDR_FLIGHT_CTRL = 0x10
    ADDR_NAV_GAIN = 0x14
    ADDR_ATTITUDE_REF = 0x18
    ADDR_SENSOR_CFG = 0x1C
    ADDR_PYRO_ARM = 0x20
    ADDR_GPIO_ATOMIC = 0x24
    ADDR_ADC_CTRL = 0x30
    ADDR_ADC_SAMPLE_CNT = 0x34
    ADDR_RF_TRIGGER = 0x38
    ADDR_IRQ_STATUS = 0x3C
    ADDR_CH_0_THRESHOLD = 0x40
    ADDR_CH_1_THRESHOLD = 0x44
    ADDR_CH_2_THRESHOLD = 0x48
    ADDR_CH_3_THRESHOLD = 0x4C
    ADDR_TELEM_FIFO = 0x50
    ADDR_RF_CMD_MBOX = 0x54
    ADDR_RF_PKT_HDR = 0x60
    ADDR_RF_PKT_DATA = 0x64
    ADDR_RF_PKT_COMMIT = 0x68
    ADDR_RF_MAGIC_ID = 0x100
    ADDR_RF_SCHEMA_HASH = 0x104
    ADDR_RF_HEALTH_FLAGS = 0x108
    ADDR_RF_FAULT_ADDR = 0x10C
    ADDR_RF_ERR_COUNTERS = 0x110
    ADDR_RF_SEC_COUNTERS = 0x114
    ADDR_RF_SCRUB_CTRL = 0x118


class SpacecraftCtrlRegBlock(Elaboratable):
    """Typed Amaranth/nMigen BlackBox Elaboratable wrapping `spacecraft_ctrl_regblock.sv`."""

    def __init__(self) -> None:
        self.req_valid         = Signal()
        self.req_ready         = Signal()
        self.req_write         = Signal()
        self.req_addr          = Signal(12)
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
        m.submodules.spacecraft_ctrl_inst = Instance(
            "spacecraft_ctrl_regblock",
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
