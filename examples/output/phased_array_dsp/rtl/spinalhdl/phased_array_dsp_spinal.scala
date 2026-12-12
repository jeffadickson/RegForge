// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: rtl/spinalhdl/phased_array_dsp_spinal.scala | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `phased_array_dsp`
// Schema Hash: 0xF0BA1CA9 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.phased_array_dsp

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `phased_array_dsp_regblock` RTL. */
class PhasedArrayDspRegBlockBlackBox extends BlackBox {
  setBlackBoxName("phased_array_dsp_regblock")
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
  addRTLPath("../phased_array_dsp_regblock.sv")
}
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
