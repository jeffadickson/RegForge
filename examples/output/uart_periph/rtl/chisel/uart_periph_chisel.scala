// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `uart_periph`
// Schema Hash: 0xACA6297F | Data Width: 32 | Addr Width: 8
// =============================================================================
package regforge.uart_periph

import chisel3._
import chisel3.util._

object UartPeriphRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("ACA6297F", 16)
  val AddrWidth: Int     = 8
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_CTRL: BigInt = BigInt("0", 16)
  val ADDR_BAUD_DIV: BigInt = BigInt("4", 16)
  val ADDR_STATUS: BigInt = BigInt("8", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("C", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("10", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("14", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("18", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("1C", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("20", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("24", 16)
}

/** Chisel BlackBox wrapping the verified `uart_periph_regblock` SystemVerilog module. */
class UartPeriphRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "uart_periph_regblock"
  val io = IO(new Bundle {
    val clk              = Input(Clock())
    val rst_n            = Input(Bool())
    val req_valid        = Input(Bool())
    val req_ready        = Output(Bool())
    val req_write        = Input(Bool())
    val req_addr         = Input(UInt(8.W))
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
  addResource("/uart_periph_regblock.sv")
}
