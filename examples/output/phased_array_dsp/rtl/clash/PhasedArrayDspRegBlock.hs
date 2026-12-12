-- -----------------------------------------------------------------------------
-- CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
-- Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
-- SPDX-License-Identifier: MIT
-- Author: RF FPGA Architecture Team
-- Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
-- File: rtl/clash/PhasedArrayDspRegBlock.hs | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
-- -----------------------------------------------------------------------------
-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `phased_array_dsp`
-- Schema Hash: 0xF0BA1CA9 | Data Width: 32 | Addr Width: 10
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.PhasedArrayDspRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 10
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0xF0BA1CA9

addrRFTXLOCK :: RegAddr
addrRFTXLOCK = 0x0
addrARRAYCTRL :: RegAddr
addrARRAYCTRL = 0x4
addrTRPOWER :: RegAddr
addrTRPOWER = 0x8
addrDACCTRL :: RegAddr
addrDACCTRL = 0xC
addrTEMPSNS :: RegAddr
addrTEMPSNS = 0x10
addrCH0PHASEGAIN :: RegAddr
addrCH0PHASEGAIN = 0x20
addrCH0RSSI :: RegAddr
addrCH0RSSI = 0x24
addrCH1PHASEGAIN :: RegAddr
addrCH1PHASEGAIN = 0x30
addrCH1RSSI :: RegAddr
addrCH1RSSI = 0x34
addrCH2PHASEGAIN :: RegAddr
addrCH2PHASEGAIN = 0x40
addrCH2RSSI :: RegAddr
addrCH2RSSI = 0x44
addrCH3PHASEGAIN :: RegAddr
addrCH3PHASEGAIN = 0x50
addrCH3RSSI :: RegAddr
addrCH3RSSI = 0x54
addrBEAMWEIGHTLUT :: RegAddr
addrBEAMWEIGHTLUT = 0x80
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

-- | Clash Verilog BlackBox binding to `phased_array_dsp_regblock` (clk, rst_n).
{-# NOINLINE phased_array_dspRegBlockBB #-}
phased_array_dspRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
phased_array_dspRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN phased_array_dspRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.PhasedArrayDspRegBlock.phased_array_dspRegBlockBB
  kind: Declaration
  template: |-
    phased_array_dsp_regblock ~GENSYM[phased_array_dsp_inst][0] (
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
-- -----------------------------------------------------------------------------
-- Verify Schema Hash Against FPGA Bitstream
-- CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
-- -----------------------------------------------------------------------------
