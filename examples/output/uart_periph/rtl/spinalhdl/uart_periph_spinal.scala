// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `uart_periph`
// Schema Hash: 0xACA6297F | Data Width: 32 | Addr Width: 8
// =============================================================================
package regforge.uart_periph

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `uart_periph_regblock` RTL. */
class UartPeriphRegBlockBlackBox extends BlackBox {
  setBlackBoxName("uart_periph_regblock")
  val io = new Bundle {
    val clk               = in Bool()
    val rst_n             = in Bool()
    val req_valid         = in Bool()
    val req_ready         = out Bool()
    val req_write         = in Bool()
    val req_addr          = in UInt(8 bits)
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
  addRTLPath("../uart_periph_regblock.sv")
}
