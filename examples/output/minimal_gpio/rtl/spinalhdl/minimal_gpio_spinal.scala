// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `minimal_gpio`
// Schema Hash: 0xC2D95A5F | Data Width: 32 | Addr Width: 8
// =============================================================================
package regforge.minimal_gpio

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `minimal_gpio_regblock` RTL. */
class MinimalGpioRegBlockBlackBox extends BlackBox {
  setBlackBoxName("minimal_gpio_regblock")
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
  addRTLPath("../minimal_gpio_regblock.sv")
}
