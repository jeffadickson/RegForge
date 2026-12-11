// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `sensor_hub`
// Schema Hash: 0x3943EEB6 | Data Width: 32 | Addr Width: 12
// =============================================================================
package regforge.sensor_hub

import chisel3._
import chisel3.util._

object SensorHubRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("3943EEB6", 16)
  val AddrWidth: Int     = 12
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_CTRL: BigInt = BigInt("0", 16)
  val ADDR_CAL_COEFF: BigInt = BigInt("4", 16)
  val ADDR_IRQ_STAT: BigInt = BigInt("8", 16)
}

/** Chisel BlackBox wrapping the verified `sensor_hub_regblock` SystemVerilog module. */
class SensorHubRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "sensor_hub_regblock"
  val io = IO(new Bundle {
    val clk              = Input(Clock())
    val rst_n            = Input(Bool())
    val req_valid        = Input(Bool())
    val req_ready        = Output(Bool())
    val req_write        = Input(Bool())
    val req_addr         = Input(UInt(12.W))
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
  addResource("/sensor_hub_regblock.sv")
}
