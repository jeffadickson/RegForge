// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: rtl/chisel/phased_array_dsp_chisel.scala | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `phased_array_dsp`
// Schema Hash: 0xF0BA1CA9 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.phased_array_dsp

import chisel3._
import chisel3.util._

object PhasedArrayDspRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("F0BA1CA9", 16)
  val AddrWidth: Int     = 10
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_RF_TX_LOCK: BigInt = BigInt("0", 16)
  val ADDR_ARRAY_CTRL: BigInt = BigInt("4", 16)
  val ADDR_TR_POWER: BigInt = BigInt("8", 16)
  val ADDR_DAC_CTRL: BigInt = BigInt("C", 16)
  val ADDR_TEMP_SNS: BigInt = BigInt("10", 16)
  val ADDR_CH0_PHASE_GAIN: BigInt = BigInt("20", 16)
  val ADDR_CH0_RSSI: BigInt = BigInt("24", 16)
  val ADDR_CH1_PHASE_GAIN: BigInt = BigInt("30", 16)
  val ADDR_CH1_RSSI: BigInt = BigInt("34", 16)
  val ADDR_CH2_PHASE_GAIN: BigInt = BigInt("40", 16)
  val ADDR_CH2_RSSI: BigInt = BigInt("44", 16)
  val ADDR_CH3_PHASE_GAIN: BigInt = BigInt("50", 16)
  val ADDR_CH3_RSSI: BigInt = BigInt("54", 16)
  val ADDR_BEAM_WEIGHT_LUT: BigInt = BigInt("80", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("110", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("114", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("118", 16)
}

/** Chisel BlackBox wrapping the verified `phased_array_dsp_regblock` SystemVerilog module. */
class PhasedArrayDspRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "phased_array_dsp_regblock"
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
  addResource("/phased_array_dsp_regblock.sv")
}
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
