# -----------------------------------------------------------------------------
# UNCLASSIFIED // FLIGHT INSTRUMENTATION
# Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
# SPDX-License-Identifier: MIT
# Author: Avionics FPGA & Embedded Team
# 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
# Ground Support Equipment (GSE) Python Verification Script
# File: rtl/amaranth/adc24_ctrl_amaranth.py | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
# -----------------------------------------------------------------------------
"""RegForge Auto-Generated Amaranth / nMigen HDL Wrapper for `adc24_ctrl`.
Schema Hash: 0x905DE9C1 | Data Width: 24 | Addr Width: 10
"""
from __future__ import annotations

try:
    from amaranth import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal
except ImportError:  # Fallback for legacy nMigen installations
    from nmigen import ClockSignal, Elaboratable, Instance, Module, ResetSignal, Signal  # type: ignore


class Adc24CtrlRegs:
    """Compile-time register map constants for Amaranth/nMigen testbenches & SoCs."""
    MAGIC_ID    = 0x52464731
    SCHEMA_HASH = 0x905DE9C1
    ADDR_WIDTH  = 10
    DATA_WIDTH  = 24
    BYTE_WIDTH  = 3
    ADDR_CAL_LOCK = 0x0
    ADDR_ADC_CTRL = 0x4
    ADDR_CAL_OFFSET_24 = 0x8
    ADDR_CAL_SCALE_24 = 0xC
    ADDR_SAMPLE_DATA = 0x10
    ADDR_RF_MAGIC_ID = 0x100
    ADDR_RF_SCHEMA_HASH = 0x104
    ADDR_RF_HEALTH_FLAGS = 0x108
    ADDR_RF_FAULT_ADDR = 0x10C
    ADDR_RF_SCRUB_CTRL = 0x110


class Adc24CtrlRegBlock(Elaboratable):
    """Typed Amaranth/nMigen BlackBox Elaboratable wrapping `adc24_ctrl_regblock.sv`."""

    def __init__(self) -> None:
        self.req_valid         = Signal()
        self.req_ready         = Signal()
        self.req_write         = Signal()
        self.req_addr          = Signal(10)
        self.req_wdata         = Signal(24)
        self.req_wstrb         = Signal(3)
        self.resp_valid        = Signal()
        self.resp_rdata        = Signal(24)
        self.resp_err          = Signal()
        self.irq_fault_o       = Signal()
        self.irq_o             = Signal()
        self.ecc_scrub_pulse_o = Signal()
        self.health_summary_o  = Signal(64)

    def elaborate(self, platform) -> Module:
        m = Module()
        rst_sig = ~ResetSignal("sync")
        m.submodules.adc24_ctrl_inst = Instance(
            "adc24_ctrl_regblock",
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
# End of RegForge auto-generated artifact — Do not edit manually.
# UNCLASSIFIED // FLIGHT INSTRUMENTATION
# -----------------------------------------------------------------------------
