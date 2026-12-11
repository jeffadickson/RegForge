-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `spacecraft_ctrl`
-- Schema Hash: 0x70267F44 | Data Width: 32 | Addr Width: 12
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.SpacecraftCtrlRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 12
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0x70267F44

addrFLIGHTLOCK :: RegAddr
addrFLIGHTLOCK = 0x0
addrBOOTCFGLOCK :: RegAddr
addrBOOTCFGLOCK = 0x4
addrFLIGHTCTRL :: RegAddr
addrFLIGHTCTRL = 0x10
addrNAVGAIN :: RegAddr
addrNAVGAIN = 0x14
addrATTITUDEREF :: RegAddr
addrATTITUDEREF = 0x18
addrSENSORCFG :: RegAddr
addrSENSORCFG = 0x1C
addrPYROARM :: RegAddr
addrPYROARM = 0x20
addrGPIOATOMIC :: RegAddr
addrGPIOATOMIC = 0x24
addrADCCTRL :: RegAddr
addrADCCTRL = 0x30
addrADCSAMPLECNT :: RegAddr
addrADCSAMPLECNT = 0x34
addrRFTRIGGER :: RegAddr
addrRFTRIGGER = 0x38
addrIRQSTATUS :: RegAddr
addrIRQSTATUS = 0x3C
addrCH0THRESHOLD :: RegAddr
addrCH0THRESHOLD = 0x40
addrCH1THRESHOLD :: RegAddr
addrCH1THRESHOLD = 0x44
addrCH2THRESHOLD :: RegAddr
addrCH2THRESHOLD = 0x48
addrCH3THRESHOLD :: RegAddr
addrCH3THRESHOLD = 0x4C
addrTELEMFIFO :: RegAddr
addrTELEMFIFO = 0x50
addrRFCMDMBOX :: RegAddr
addrRFCMDMBOX = 0x54
addrRFPKTHDR :: RegAddr
addrRFPKTHDR = 0x60
addrRFPKTDATA :: RegAddr
addrRFPKTDATA = 0x64
addrRFPKTCOMMIT :: RegAddr
addrRFPKTCOMMIT = 0x68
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

-- | Clash Verilog BlackBox binding to `spacecraft_ctrl_regblock` (clk, rst_n).
{-# NOINLINE spacecraft_ctrlRegBlockBB #-}
spacecraft_ctrlRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
spacecraft_ctrlRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN spacecraft_ctrlRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.SpacecraftCtrlRegBlock.spacecraft_ctrlRegBlockBB
  kind: Declaration
  template: |-
    spacecraft_ctrl_regblock ~GENSYM[spacecraft_ctrl_inst][0] (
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
