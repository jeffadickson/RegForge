// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// File: rtl/chisel/adc24_ctrl_chisel.scala | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `adc24_ctrl`
// Schema Hash: 0x905DE9C1 | Data Width: 24 | Addr Width: 10
// =============================================================================
package regforge.adc24_ctrl

import chisel3._
import chisel3.util._

object Adc24CtrlRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("905DE9C1", 16)
  val AddrWidth: Int     = 10
  val DataWidth: Int     = 24
  val ByteWidth: Int     = 3
  val ADDR_CAL_LOCK: BigInt = BigInt("0", 16)
  val ADDR_ADC_CTRL: BigInt = BigInt("4", 16)
  val ADDR_CAL_OFFSET_24: BigInt = BigInt("8", 16)
  val ADDR_CAL_SCALE_24: BigInt = BigInt("C", 16)
  val ADDR_SAMPLE_DATA: BigInt = BigInt("10", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("110", 16)
}

/** Chisel BlackBox wrapping the verified `adc24_ctrl_regblock` SystemVerilog module. */
class Adc24CtrlRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "adc24_ctrl_regblock"
  val io = IO(new Bundle {
    val clk              = Input(Clock())
    val rst_n            = Input(Bool())
    val req_valid        = Input(Bool())
    val req_ready        = Output(Bool())
    val req_write        = Input(Bool())
    val req_addr         = Input(UInt(10.W))
    val req_wdata        = Input(UInt(24.W))
    val req_wstrb        = Input(UInt(3.W))
    val resp_valid       = Output(Bool())
    val resp_rdata       = Output(UInt(24.W))
    val resp_err         = Output(Bool())
    val irq_fault_o      = Output(Bool())
    val irq_o            = Output(Bool())
    val ecc_scrub_pulse_o = Output(Bool())
    val health_summary_o = Output(UInt(64.W))
  })
  addResource("/adc24_ctrl_regblock.sv")
}
// -----------------------------------------------------------------------------
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
