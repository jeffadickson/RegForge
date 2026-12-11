// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `spacecraft_ctrl`
// Schema Hash: 0x70267F44 | Data Width: 32 | Addr Width: 12
// =============================================================================
package regforge.spacecraft_ctrl

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `spacecraft_ctrl_regblock` RTL. */
class SpacecraftCtrlRegBlockBlackBox extends BlackBox {
  setBlackBoxName("spacecraft_ctrl_regblock")
  val io = new Bundle {
    val clk               = in Bool()
    val rst_n             = in Bool()
    val req_valid         = in Bool()
    val req_ready         = out Bool()
    val req_write         = in Bool()
    val req_addr          = in UInt(12 bits)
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
  addRTLPath("../spacecraft_ctrl_regblock.sv")
}
