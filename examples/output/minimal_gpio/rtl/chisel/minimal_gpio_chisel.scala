// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `minimal_gpio`
// Schema Hash: 0xC2D95A5F | Data Width: 32 | Addr Width: 8
// =============================================================================
package regforge.minimal_gpio

import chisel3._
import chisel3.util._

object MinimalGpioRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("C2D95A5F", 16)
  val AddrWidth: Int     = 8
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_GPIO_OUT: BigInt = BigInt("0", 16)
  val ADDR_GPIO_DIR: BigInt = BigInt("4", 16)
  val ADDR_GPIO_IN: BigInt = BigInt("8", 16)
  val ADDR_PWM_CFG: BigInt = BigInt("C", 16)
}

/** Chisel BlackBox wrapping the verified `minimal_gpio_regblock` SystemVerilog module. */
class MinimalGpioRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "minimal_gpio_regblock"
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
  addResource("/minimal_gpio_regblock.sv")
}
