// =============================================================================
// RegForge Auto-Generated Chisel 3/6 Integration Wrapper for `spacecraft_ctrl`
// Schema Hash: 0x70267F44 | Data Width: 32 | Addr Width: 12
// =============================================================================
package regforge.spacecraft_ctrl

import chisel3._
import chisel3.util._

object SpacecraftCtrlRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("70267F44", 16)
  val AddrWidth: Int     = 12
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_FLIGHT_LOCK: BigInt = BigInt("0", 16)
  val ADDR_BOOT_CFG_LOCK: BigInt = BigInt("4", 16)
  val ADDR_FLIGHT_CTRL: BigInt = BigInt("10", 16)
  val ADDR_NAV_GAIN: BigInt = BigInt("14", 16)
  val ADDR_ATTITUDE_REF: BigInt = BigInt("18", 16)
  val ADDR_SENSOR_CFG: BigInt = BigInt("1C", 16)
  val ADDR_PYRO_ARM: BigInt = BigInt("20", 16)
  val ADDR_GPIO_ATOMIC: BigInt = BigInt("24", 16)
  val ADDR_ADC_CTRL: BigInt = BigInt("30", 16)
  val ADDR_ADC_SAMPLE_CNT: BigInt = BigInt("34", 16)
  val ADDR_RF_TRIGGER: BigInt = BigInt("38", 16)
  val ADDR_IRQ_STATUS: BigInt = BigInt("3C", 16)
  val ADDR_CH_0_THRESHOLD: BigInt = BigInt("40", 16)
  val ADDR_CH_1_THRESHOLD: BigInt = BigInt("44", 16)
  val ADDR_CH_2_THRESHOLD: BigInt = BigInt("48", 16)
  val ADDR_CH_3_THRESHOLD: BigInt = BigInt("4C", 16)
  val ADDR_TELEM_FIFO: BigInt = BigInt("50", 16)
  val ADDR_RF_CMD_MBOX: BigInt = BigInt("54", 16)
  val ADDR_RF_PKT_HDR: BigInt = BigInt("60", 16)
  val ADDR_RF_PKT_DATA: BigInt = BigInt("64", 16)
  val ADDR_RF_PKT_COMMIT: BigInt = BigInt("68", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("110", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("114", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("118", 16)
}

/** Chisel BlackBox wrapping the verified `spacecraft_ctrl_regblock` SystemVerilog module. */
class SpacecraftCtrlRegBlockBlackBox extends BlackBox with HasBlackBoxResource {
  override def desiredName: String = "spacecraft_ctrl_regblock"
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
  addResource("/spacecraft_ctrl_regblock.sv")
}
