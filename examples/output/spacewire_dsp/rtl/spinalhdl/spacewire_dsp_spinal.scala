// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `spacewire_dsp`
// Schema Hash: 0x3FD47C99 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.spacewire_dsp

import spinal.core._

object SpacewireDspRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("3FD47C99", 16)
  val AddrWidth: Int     = 10
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_LINK_LOCK: BigInt = BigInt("0", 16)
  val ADDR_LINK_CTRL: BigInt = BigInt("4", 16)
  val ADDR_ROUTE_KEY: BigInt = BigInt("8", 16)
  val ADDR_LINK_STATUS: BigInt = BigInt("C", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("110", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("114", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("118", 16)
}

/** SpinalHDL BlackBox wrapping the formally verified `spacewire_dsp_regblock` RTL. */
class SpacewireDspRegBlockBlackBox extends BlackBox {
  setBlackBoxName("spacewire_dsp_regblock")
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
  addRTLPath("../spacewire_dsp_regblock.sv")
}
