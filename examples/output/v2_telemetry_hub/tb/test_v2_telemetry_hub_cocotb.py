# -----------------------------------------------------------------------------
# DO-254 DAL-B SHARED LIBRARY
# Copyright (c) 2026 RegForge Aerospace Systems
# SPDX-License-Identifier: MIT
# File: tb/test_v2_telemetry_hub_cocotb.py | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
# -----------------------------------------------------------------------------
"""Auto-generated Cocotb testbench for `v2_telemetry_hub_regblock`."""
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
async def test_v2_telemetry_hub_reset_and_fingerprint(dut):
    cocotb.start_soon(Clock(dut.clk, 10, units='ns').start())
    dut.rst_n.value = 0
    dut.req_valid.value = 0
    for _ in range(5): await RisingEdge(dut.clk)
    dut.rst_n.value = 1
    for _ in range(5): await RisingEdge(dut.clk)
    val, err = await bus_read(dut, 0x100)
    assert err == 0 and val == 0x52464731
    val, err = await bus_read(dut, 0x104)
    assert err == 0 and val == 0xF450C57F
