# -----------------------------------------------------------------------------
# CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
# Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
# SPDX-License-Identifier: MIT
# Author: RF FPGA Architecture Team
# Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
# File: rtl/amaranth/phased_array_dsp_amaranth.py | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
# -----------------------------------------------------------------------------
"""RegForge Auto-Generated Amaranth / nMigen HDL Wrapper for `phased_array_dsp`.
Schema Hash: 0xF0BA1CA9 | Data Width: 32 | Addr Width: 10
"""
from __future__ import annotations

try:
    from amaranth import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal
except ImportError:  # Fallback for legacy nMigen installations
    from nmigen import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal  # type: ignore


class PhasedArrayDspRegs:
    """Compile-time register map constants for Amaranth/nMigen testbenches & SoCs."""
    MAGIC_ID    = 0x52464731
    SCHEMA_HASH = 0xF0BA1CA9
    ADDR_WIDTH  = 10
    DATA_WIDTH  = 32
    BYTE_WIDTH  = 4
    ADDR_RF_TX_LOCK = 0x0
    ADDR_ARRAY_CTRL = 0x4
    ADDR_TR_POWER = 0x8
    ADDR_DAC_CTRL = 0xC
    ADDR_TEMP_SNS = 0x10
    ADDR_CH0_PHASE_GAIN = 0x20
    ADDR_CH0_RSSI = 0x24
    ADDR_CH1_PHASE_GAIN = 0x30
    ADDR_CH1_RSSI = 0x34
    ADDR_CH2_PHASE_GAIN = 0x40
    ADDR_CH2_RSSI = 0x44
    ADDR_CH3_PHASE_GAIN = 0x50
    ADDR_CH3_RSSI = 0x54
    ADDR_BEAM_WEIGHT_LUT = 0x80
    ADDR_RF_MAGIC_ID = 0x100
    ADDR_RF_SCHEMA_HASH = 0x104
    ADDR_RF_HEALTH_FLAGS = 0x108
    ADDR_RF_FAULT_ADDR = 0x10C
    ADDR_RF_ERR_COUNTERS = 0x110
    ADDR_RF_SEC_COUNTERS = 0x114
    ADDR_RF_SCRUB_CTRL = 0x118


class PhasedArrayDspRegBlock(Elaboratable):
    """Typed Amaranth/nMigen BlackBox Elaboratable wrapping `phased_array_dsp_regblock.sv`."""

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
        m.submodules.phased_array_dsp_inst = Instance(
            "phased_array_dsp_regblock",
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
# -----------------------------------------------------------------------------
# Verify Schema Hash Against FPGA Bitstream
# CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
# -----------------------------------------------------------------------------
