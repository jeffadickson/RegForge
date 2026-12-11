// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: rtl/chisel/v2_telemetry_hub_chisel.scala | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `v2_telemetry_hub`
// Schema Hash: 0xF450C57F | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.v2_telemetry_hub

import chisel3._
import chisel3.util._

object V2TelemetryHubRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("F450C57F", 16)
  val AddrWidth: Int     = 10
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_ARM_LOCK: BigInt = BigInt("0", 16)
  val ADDR_MASTER_CTRL: BigInt = BigInt("4", 16)
  val ADDR_CAL_SCALE: BigInt = BigInt("8", 16)
  val ADDR_CH0_CTRL: BigInt = BigInt("40", 16)
  val ADDR_CH0_DATA: BigInt = BigInt("44", 16)
  val ADDR_CH1_CTRL: BigInt = BigInt("50", 16)
  val ADDR_CH1_DATA: BigInt = BigInt("54", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("110", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("114", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("118", 16)
}

/** Chisel BlackBox wrapping the verified `v2_telemetry_hub_regblock` SystemVerilog module. */
class V2TelemetryHubRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "v2_telemetry_hub_regblock"
  val io = IO(new Bundle {
    val clk              = Input(Clock())
    val rst_n            = Input(Bool())
    val req_valid        = Input(Bool())
    val req_ready        = Output(Bool())
    val req_write        = Input(Bool())
    val req_addr         = Input(UInt(10.W))
    val req_wdata        = Input(UInt(32.W))
    val req_wstrb        = Input(UInt(4.W))
    val resp_valid       = Output(Bool())
    val resp_rdata       = Output(UInt(32.W))
    val resp_err         = Output(Bool())
    val irq_fault_o      = Output(Bool())
    val irq_o            = Output(Bool())
    val ecc_scrub_pulse_o = Output(Bool())
    val health_summary_o = Output(UInt(64.W))
  })
  addResource("/v2_telemetry_hub_regblock.sv")
}
