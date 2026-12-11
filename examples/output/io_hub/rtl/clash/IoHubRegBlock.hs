-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `io_hub`
-- Schema Hash: 0x63F717C3 | Data Width: 32 | Addr Width: 10
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.IoHubRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 10
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0x63F717C3

addrHUBCTRL :: RegAddr
addrHUBCTRL = 0x0
addrCMDFIFO :: RegAddr
addrCMDFIFO = 0x4
addrRESPFIFO :: RegAddr
addrRESPFIFO = 0x8
addrSTREAMFIFO :: RegAddr
addrSTREAMFIFO = 0xC
addrWAVERAM :: RegAddr
addrWAVERAM = 0x40
addrPKTCOUNTER :: RegAddr
addrPKTCOUNTER = 0x80
addrHUBCTRLALIAS :: RegAddr
addrHUBCTRLALIAS = 0x84
addrAESKEY128W0 :: RegAddr
addrAESKEY128W0 = 0x90
addrAESKEY128W1 :: RegAddr
addrAESKEY128W1 = 0x94
addrAESKEY128W2 :: RegAddr
addrAESKEY128W2 = 0x98
addrAESKEY128W3 :: RegAddr
addrAESKEY128W3 = 0x9C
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

-- | Clash Verilog BlackBox binding to `io_hub_regblock` (clk, rst_n).
{-# NOINLINE io_hubRegBlockBB #-}
io_hubRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
io_hubRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN io_hubRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.IoHubRegBlock.io_hubRegBlockBB
  kind: Declaration
  template: |-
    io_hub_regblock ~GENSYM[io_hub_inst][0] (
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
