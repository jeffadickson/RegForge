// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `watchdog_ctrl`
// Schema Hash: 0x8C864F37 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.watchdog_ctrl

import spinal.core._

object WatchdogCtrlRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("8C864F37", 16)
  val AddrWidth: Int     = 10
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_WDT_LOCK: BigInt = BigInt("0", 16)
  val ADDR_WDT_PRESCALE_LOCK: BigInt = BigInt("4", 16)
  val ADDR_WDT_CTRL: BigInt = BigInt("10", 16)
  val ADDR_WDT_KICK: BigInt = BigInt("14", 16)
  val ADDR_WDT_PERIOD: BigInt = BigInt("18", 16)
  val ADDR_WDT_STATUS: BigInt = BigInt("1C", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("110", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("114", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("118", 16)
}

/** SpinalHDL BlackBox wrapping the formally verified `watchdog_ctrl_regblock` RTL. */
class WatchdogCtrlRegBlockBlackBox extends BlackBox {
  setBlackBoxName("watchdog_ctrl_regblock")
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
  addRTLPath("../watchdog_ctrl_regblock.sv")
}
