# -----------------------------------------------------------------------------
# UNCLASSIFIED // FLIGHT INSTRUMENTATION
# Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
# SPDX-License-Identifier: MIT
# Author: Avionics FPGA & Embedded Team
# 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
# Ground Support Equipment (GSE) Python Verification Script
# File: tb/test_adc24_ctrl_cocotb.py | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
# -----------------------------------------------------------------------------
"""Auto-generated Cocotb testbench for `adc24_ctrl_regblock`."""
import cocotb
from cocotb.clock import Clock
from cocotb.triggers import RisingEdge

async def bus_read(dut, addr: int) -> tuple[int, int]:
    dut.req_valid.value = 1
    dut.req_write.value = 0
    dut.req_addr.value = addr
    dut.req_wstrb.value = 7
    await RisingEdge(dut.clk)
    dut.req_valid.value = 0
    while int(dut.resp_valid.value) == 0:
        await RisingEdge(dut.clk)
    return int(dut.resp_rdata.value), int(dut.resp_err.value)

async def bus_write(dut, addr: int, data: int, wstrb: int = 0xFF) -> int:
    dut.req_valid.value = 1
    dut.req_write.value = 1
    dut.req_addr.value = addr
    dut.req_wdata.value = data
    dut.req_wstrb.value = wstrb & 7
    await RisingEdge(dut.clk)
    dut.req_valid.value = 0
    while int(dut.resp_valid.value) == 0:
        await RisingEdge(dut.clk)
    return int(dut.resp_err.value)

@cocotb.test()
async def test_adc24_ctrl_reset_and_fingerprint(dut):
    cocotb.start_soon(Clock(dut.clk, 10, units='ns').start())
    dut.rst_n.value = 0
    dut.req_valid.value = 0
    for _ in range(5): await RisingEdge(dut.clk)
    dut.rst_n.value = 1
    for _ in range(5): await RisingEdge(dut.clk)
    val, err = await bus_read(dut, 0x100)
    assert err == 0 and val == 0x464731
    val, err = await bus_read(dut, 0x104)
    assert err == 0 and val == 0x5DE9C1
# -----------------------------------------------------------------------------
# End of RegForge auto-generated artifact — Do not edit manually.
# UNCLASSIFIED // FLIGHT INSTRUMENTATION
# -----------------------------------------------------------------------------
