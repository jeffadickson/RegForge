-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `spacewire_dsp`
-- Schema Hash: 0x3FD47C99 | Data Width: 32 | Addr Width: 10
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.SpacewireDspRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 10
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0x3FD47C99

addrLINKLOCK :: RegAddr
addrLINKLOCK = 0x0
addrLINKCTRL :: RegAddr
addrLINKCTRL = 0x4
addrROUTEKEY :: RegAddr
addrROUTEKEY = 0x8
addrLINKSTATUS :: RegAddr
addrLINKSTATUS = 0xC
addrRFMAGICID :: RegAddr
addrRFMAGICID = 0x100
addrRFSCHEMAHASH :: RegAddr
addrRFSCHEMAHASH = 0x104
addrRFHEALTHFLAGS :: RegAddr
addrRFHEALTHFLAGS = 0x108
addrRFFAULTADDR :: RegAddr
addrRFFAULTADDR = 0x10C
addrRFERRCOUNTERS :: RegAddr
addrRFERRCOUNTERS = 0x110
addrRFSECCOUNTERS :: RegAddr
addrRFSECCOUNTERS = 0x114
addrRFSCRUBCTRL :: RegAddr
addrRFSCRUBCTRL = 0x118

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

-- | Clash Verilog BlackBox binding to `spacewire_dsp_regblock` (clk, rst_n).
{-# NOINLINE spacewire_dspRegBlockBB #-}
spacewire_dspRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
spacewire_dspRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN spacewire_dspRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.SpacewireDspRegBlock.spacewire_dspRegBlockBB
  kind: Declaration
  template: |-
    spacewire_dsp_regblock ~GENSYM[spacewire_dsp_inst][0] (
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
