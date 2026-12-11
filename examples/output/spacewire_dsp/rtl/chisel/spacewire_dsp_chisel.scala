// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `spacewire_dsp`
// Schema Hash: 0x3FD47C99 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.spacewire_dsp

import chisel3._
import chisel3.util._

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

/** Chisel BlackBox wrapping the verified `spacewire_dsp_regblock` SystemVerilog module. */
class SpacewireDspRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "spacewire_dsp_regblock"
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
  addResource("/spacewire_dsp_regblock.sv")
}
