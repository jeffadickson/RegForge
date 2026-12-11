-- -----------------------------------------------------------------------------
-- UNCLASSIFIED // FLIGHT INSTRUMENTATION
-- Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
-- SPDX-License-Identifier: MIT
-- Author: Avionics FPGA & Embedded Team
-- 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
-- File: rtl/clash/Adc24CtrlRegBlock.hs | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
-- -----------------------------------------------------------------------------
-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `adc24_ctrl`
-- Schema Hash: 0x905DE9C1 | Data Width: 24 | Addr Width: 10
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.Adc24CtrlRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 10
type RegData = BitVector 24
type RegStrb = BitVector 3

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0x905DE9C1

addrCALLOCK :: RegAddr
addrCALLOCK = 0x0
addrADCCTRL :: RegAddr
addrADCCTRL = 0x4
addrCALOFFSET24 :: RegAddr
addrCALOFFSET24 = 0x8
addrCALSCALE24 :: RegAddr
addrCALSCALE24 = 0xC
addrSAMPLEDATA :: RegAddr
addrSAMPLEDATA = 0x10
addrRFMAGICID :: RegAddr
addrRFMAGICID = 0x100
addrRFSCHEMAHASH :: RegAddr
addrRFSCHEMAHASH = 0x104
addrRFHEALTHFLAGS :: RegAddr
addrRFHEALTHFLAGS = 0x108
addrRFFAULTADDR :: RegAddr
addrRFFAULTADDR = 0x10C
addrRFSCRUBCTRL :: RegAddr
addrRFSCRUBCTRL = 0x110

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

-- | Clash Verilog BlackBox binding to `adc24_ctrl_regblock` (clk, rst_n).
{-# NOINLINE adc24_ctrlRegBlockBB #-}
adc24_ctrlRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
adc24_ctrlRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN adc24_ctrlRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.Adc24CtrlRegBlock.adc24_ctrlRegBlockBB
  kind: Declaration
  template: |-
    adc24_ctrl_regblock ~GENSYM[adc24_ctrl_inst][0] (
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
-- End of RegForge auto-generated artifact — Do not edit manually.
-- UNCLASSIFIED // FLIGHT INSTRUMENTATION
-- -----------------------------------------------------------------------------
