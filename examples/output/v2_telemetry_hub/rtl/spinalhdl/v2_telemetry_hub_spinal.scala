// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: rtl/spinalhdl/v2_telemetry_hub_spinal.scala | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `v2_telemetry_hub`
// Schema Hash: 0xF450C57F | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.v2_telemetry_hub

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `v2_telemetry_hub_regblock` RTL. */
class V2TelemetryHubRegBlockBlackBox extends BlackBox {
  setBlackBoxName("v2_telemetry_hub_regblock")
  val io = new Bundle {
    val clk               = in Bool()
    val rst_n             = in Bool()
    val req_valid         = in Bool()
    val req_ready         = out Bool()
    val req_write         = in Bool()
    val req_addr          = in UInt(10 bits)
    val req_wdata         = in Bits(32 bits)
    val req_wstrb         = in Bits(4 bits)
    val resp_valid        = out Bool()
    val resp_rdata        = out Bits(32 bits)
    val resp_err          = out Bool()
    val irq_fault_o       = out Bool()
    val irq_o             = out Bool()
    val ecc_scrub_pulse_o = out Bool()
    val health_summary_o  = out Bits(64 bits)
  }
  noIoPrefix()
  mapClockDomain(clock = io.clk, reset = io.rst_n, resetActiveLevel = LOW)
  addRTLPath("../v2_telemetry_hub_regblock.sv")
}
