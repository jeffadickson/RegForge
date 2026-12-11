// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// File: rtl/spinalhdl/adc24_ctrl_spinal.scala | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `adc24_ctrl`
// Schema Hash: 0x905DE9C1 | Data Width: 24 | Addr Width: 10
// =============================================================================
package regforge.adc24_ctrl

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `adc24_ctrl_regblock` RTL. */
class Adc24CtrlRegBlockBlackBox extends BlackBox {
  setBlackBoxName("adc24_ctrl_regblock")
  val io = new Bundle {
    val clk               = in Bool()
    val rst_n             = in Bool()
    val req_valid         = in Bool()
    val req_ready         = out Bool()
    val req_write         = in Bool()
    val req_addr          = in UInt(10 bits)
    val req_wdata         = in Bits(24 bits)
    val req_wstrb         = in Bits(3 bits)
    val resp_valid        = out Bool()
    val resp_rdata        = out Bits(24 bits)
    val resp_err          = out Bool()
    val irq_fault_o       = out Bool()
    val irq_o             = out Bool()
    val ecc_scrub_pulse_o = out Bool()
    val health_summary_o  = out Bits(64 bits)
  }
  noIoPrefix()
  mapClockDomain(clock = io.clk, reset = io.rst_n, resetActiveLevel = LOW)
  addRTLPath("../adc24_ctrl_regblock.sv")
}
// -----------------------------------------------------------------------------
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
