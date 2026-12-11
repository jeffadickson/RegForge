// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `io_hub`
// Schema Hash: 0x63F717C3 | Data Width: 32 | Addr Width: 10
// =============================================================================
package regforge.io_hub

import spinal.core._

object IoHubRegs {
  val MagicId: BigInt    = BigInt("52464731", 16)
  val SchemaHash: BigInt = BigInt("63F717C3", 16)
  val AddrWidth: Int     = 10
  val DataWidth: Int     = 32
  val ByteWidth: Int     = 4
  val ADDR_HUB_CTRL: BigInt = BigInt("0", 16)
  val ADDR_CMD_FIFO: BigInt = BigInt("4", 16)
  val ADDR_RESP_FIFO: BigInt = BigInt("8", 16)
  val ADDR_STREAM_FIFO: BigInt = BigInt("C", 16)
  val ADDR_WAVE_RAM: BigInt = BigInt("40", 16)
  val ADDR_PKT_COUNTER: BigInt = BigInt("80", 16)
  val ADDR_HUB_CTRL_ALIAS: BigInt = BigInt("84", 16)
  val ADDR_AES_KEY_128_W0: BigInt = BigInt("90", 16)
  val ADDR_AES_KEY_128_W1: BigInt = BigInt("94", 16)
  val ADDR_AES_KEY_128_W2: BigInt = BigInt("98", 16)
  val ADDR_AES_KEY_128_W3: BigInt = BigInt("9C", 16)
  val ADDR_RF_MAGIC_ID: BigInt = BigInt("100", 16)
  val ADDR_RF_SCHEMA_HASH: BigInt = BigInt("104", 16)
  val ADDR_RF_HEALTH_FLAGS: BigInt = BigInt("108", 16)
  val ADDR_RF_FAULT_ADDR: BigInt = BigInt("10C", 16)
  val ADDR_RF_ERR_COUNTERS: BigInt = BigInt("110", 16)
  val ADDR_RF_SEC_COUNTERS: BigInt = BigInt("114", 16)
  val ADDR_RF_SCRUB_CTRL: BigInt = BigInt("118", 16)
}

/** SpinalHDL BlackBox wrapping the formally verified `io_hub_regblock` RTL. */
class IoHubRegBlockBlackBox extends BlackBox {
  setBlackBoxName("io_hub_regblock")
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
  addRTLPath("../io_hub_regblock.sv")
}
