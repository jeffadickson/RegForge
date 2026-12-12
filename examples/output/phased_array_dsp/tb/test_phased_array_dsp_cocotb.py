# -----------------------------------------------------------------------------
# CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
# Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
# SPDX-License-Identifier: MIT
# Author: RF FPGA Architecture Team
# Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
# File: tb/test_phased_array_dsp_cocotb.py | Block: phased_array_dsp v1.0.0 | Schema: 0x7B550336
# -----------------------------------------------------------------------------
"""Auto-generated Cocotb testbench for `phased_array_dsp_regblock`."""
import cocotb
from cocotb.clock import Clock
from cocotb.triggers import RisingEdge

async def bus_read(dut, addr: int) -> tuple[int, int]:
    dut.req_valid.value = 1
    dut.req_write.value = 0
    dut.req_addr.value = addr
    dut.req_wstrb.value = 15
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
    dut.req_wstrb.value = wstrb & 15
    await RisingEdge(dut.clk)
    dut.req_valid.value = 0
    while int(dut.resp_valid.value) == 0:
        await RisingEdge(dut.clk)
    return int(dut.resp_err.value)

@cocotb.test()
async def test_phased_array_dsp_reset_and_fingerprint(dut):
    cocotb.start_soon(Clock(dut.clk, 10, units='ns').start())
    cocotb.start_soon(Clock(dut.rf_dsp_clk, 13, units='ns').start())
    dut.rst_n.value = 0
    dut.req_valid.value = 0
    for _ in range(5): await RisingEdge(dut.clk)
    dut.rst_n.value = 1
    for _ in range(5): await RisingEdge(dut.clk)
    val, err = await bus_read(dut, 0x100)
    assert err == 0 and val == 0x52464731
    val, err = await bus_read(dut, 0x104)
    assert err == 0 and val == 0x7B550336
# -----------------------------------------------------------------------------
# Verify Schema Hash Against FPGA Bitstream
# CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
# -----------------------------------------------------------------------------
