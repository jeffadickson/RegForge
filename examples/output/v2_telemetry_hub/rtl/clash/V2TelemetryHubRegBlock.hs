-- -----------------------------------------------------------------------------
-- DO-254 DAL-B SHARED LIBRARY
-- Copyright (c) 2026 RegForge Aerospace Systems
-- SPDX-License-Identifier: MIT
-- File: rtl/clash/V2TelemetryHubRegBlock.hs | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
-- -----------------------------------------------------------------------------
-- =============================================================================
-- RegForge Auto-Generated Clash (Haskell HDL) Wrapper for `v2_telemetry_hub`
-- Schema Hash: 0xF450C57F | Data Width: 32 | Addr Width: 10
-- =============================================================================
{-# LANGUAGE DataKinds, DeriveGeneric, DeriveAnyClass, TemplateHaskell #-}
module RegForge.V2TelemetryHubRegBlock where

import Clash.Prelude
import Clash.Annotations.Primitive

type RegAddr = BitVector 10
type RegData = BitVector 32
type RegStrb = BitVector 4

magicId :: BitVector 32
magicId = 0x52464731

schemaHash :: BitVector 32
schemaHash = 0xF450C57F

addrARMLOCK :: RegAddr
addrARMLOCK = 0x0
addrMASTERCTRL :: RegAddr
addrMASTERCTRL = 0x4
addrCALSCALE :: RegAddr
addrCALSCALE = 0x8
addrCH0CTRL :: RegAddr
addrCH0CTRL = 0x40
addrCH0DATA :: RegAddr
addrCH0DATA = 0x44
addrCH1CTRL :: RegAddr
addrCH1CTRL = 0x50
addrCH1DATA :: RegAddr
addrCH1DATA = 0x54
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

-- | Clash Verilog BlackBox binding to `v2_telemetry_hub_regblock` (clk, rst_n).
{-# NOINLINE v2_telemetry_hubRegBlockBB #-}
v2_telemetry_hubRegBlockBB
  :: Clock dom -> Reset dom
  -> Signal dom Bool -> Signal dom Bool -> Signal dom RegAddr -> Signal dom RegData -> Signal dom RegStrb
  -> Signal dom (Bool, RegData, Bool, Bool, Bool)
v2_telemetry_hubRegBlockBB _ _ _ _ _ _ _ = pure (False, 0, False, False, False)
{-# ANN v2_telemetry_hubRegBlockBB (InlineYamlPrimitive [Verilog, SystemVerilog] """
BlackBox:
  name: RegForge.V2TelemetryHubRegBlock.v2_telemetry_hubRegBlockBB
  kind: Declaration
  template: |-
    v2_telemetry_hub_regblock ~GENSYM[v2_telemetry_hub_inst][0] (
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
