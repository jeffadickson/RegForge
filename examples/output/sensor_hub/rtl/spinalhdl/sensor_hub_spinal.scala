// =============================================================================
// RegForge Auto-Generated SpinalHDL Integration Wrapper for `sensor_hub`
// Schema Hash: 0x3943EEB6 | Data Width: 32 | Addr Width: 12
// =============================================================================
package regforge.sensor_hub

import spinal.core._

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

/** SpinalHDL BlackBox wrapping the formally verified `sensor_hub_regblock` RTL. */
class SensorHubRegBlockBlackBox extends BlackBox {
  setBlackBoxName("sensor_hub_regblock")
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
  addRTLPath("../sensor_hub_regblock.sv")
}
