-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `uart_periph`
-- Schema Hash: 0xACA6297F | Data Width: 32 | Addr Width: 8
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.UartPeriphRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 8
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0xACA6297F

addrCTRL :: RegAddr
addrCTRL = 0x0
addrBAUDDIV :: RegAddr
addrBAUDDIV = 0x4
addrSTATUS :: RegAddr
addrSTATUS = 0x8
addrRFMAGICID :: RegAddr
addrRFMAGICID = 0xC
addrRFSCHEMAHASH :: RegAddr
addrRFSCHEMAHASH = 0x10
addrRFHEALTHFLAGS :: RegAddr
addrRFHEALTHFLAGS = 0x14
addrRFFAULTADDR :: RegAddr
addrRFFAULTADDR = 0x18
addrRFERRCOUNTERS :: RegAddr
addrRFERRCOUNTERS = 0x1C
addrRFSECCOUNTERS :: RegAddr
addrRFSECCOUNTERS = 0x20
addrRFSCRUBCTRL :: RegAddr
addrRFSCRUBCTRL = 0x24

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

-- | Clash Verilog BlackBox binding to `uart_periph_regblock` (clk, rst_n).
{-# NOINLINE uart_periphRegBlockBB #-}
uart_periphRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
uart_periphRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN uart_periphRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.UartPeriphRegBlock.uart_periphRegBlockBB
  kind: Declaration
  template: |-
    uart_periph_regblock ~GENSYM[uart_periph_inst][0] (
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
