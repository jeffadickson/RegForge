// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `watchdog_ctrl`
// Schema Hash: 0x8C864F37 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.watchdog_ctrl

import chisel3._
import chisel3.util._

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

/** Chisel BlackBox wrapping the verified `watchdog_ctrl_regblock` SystemVerilog module. */
class WatchdogCtrlRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "watchdog_ctrl_regblock"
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
  addResource("/watchdog_ctrl_regblock.sv")
}
