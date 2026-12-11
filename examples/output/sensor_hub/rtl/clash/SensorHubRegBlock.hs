-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `sensor_hub`
-- Schema Hash: 0x3943EEB6 | Data Width: 32 | Addr Width: 12
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.SensorHubRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 12
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0x3943EEB6

addrCTRL :: RegAddr
addrCTRL = 0x0
addrCALCOEFF :: RegAddr
addrCALCOEFF = 0x4
addrIRQSTAT :: RegAddr
addrIRQSTAT = 0x8

data RegReq = RegReq
  { reqValid :: Bool
  , reqWrite :: Bool
  , reqAddr  :: RegAddr
  , reqWdata :: RegData
  , reqWstrb :: RegStrb
  } deriving (Generic, NFDataX, Show, Eq)

data RegResp = RegResp
  { respValid :: Bool
  , respRdata :: RegData
  , respErr   :: Bool
  , irqFault  :: Bool
  , irqOut    :: Bool
  } deriving (Generic, NFDataX, Show, Eq)

-- | Clash Verilog BlackBox binding to `sensor_hub_regblock` (clk, rst_n).
{-# NOINLINE sensor_hubRegBlockBB #-}
sensor_hubRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
sensor_hubRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN sensor_hubRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.SensorHubRegBlock.sensor_hubRegBlockBB
  kind: Declaration
  template: |-
    sensor_hub_regblock ~GENSYM[sensor_hub_inst][0] (
      .clk(~ARG[0]),
      .rst_n(~ARG[1]),
      .req_valid(~ARG[2]),
      .req_ready(),
      .req_write(~ARG[3]),
      .req_addr(~ARG[4]),
      .req_wdata(~ARG[5]),
      .req_wstrb(~ARG[6]),
      .resp_valid(~RESULT[0]),
      .resp_rdata(~RESULT[1]),
      .resp_err(~RESULT[2]),
      .irq_fault_o(~RESULT[3]),
      .irq_o(~RESULT[4]),
      .ecc_scrub_pulse_o(),
      .health_summary_o()
    );
""") #-}}
