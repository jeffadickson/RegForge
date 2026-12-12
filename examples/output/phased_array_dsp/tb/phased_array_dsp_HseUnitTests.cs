// -----------------------------------------------------------------------------
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
// SPDX-License-Identifier: MIT
// Author: RF FPGA Architecture Team
// Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
// File: tb/phased_array_dsp_HseUnitTests.cs | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
// -----------------------------------------------------------------------------
// Auto-generated C# RegForge.Hse Physical-Unit Conversion Verification Suite
using System;
using RegForge.Hse;

namespace RegForge.GeneratedTests;

public static class PhasedArrayDspHseUnitTests
{
    public static int RunAll(RegMapManifest manifest)
    {
        using var client = new RegForgeClient(manifest, new InMemorySimTransport(manifest));
        int checks = 0;
        static void AssertNear(string tag, double actual, double expected, double tol)
        {
            if (Math.Abs(actual - expected) > tol)
                throw new InvalidOperationException($"{tag}: expected {expected} +/- {tol}, got {actual}");
        }
        // DAC_CTRL.VBIAS (V)
        client.WriteFieldPhysical("DAC_CTRL", "VBIAS", 1.6499999999999999);
        AssertNear("DAC_CTRL.VBIAS_MID", client.ReadFieldPhysical("DAC_CTRL", "VBIAS"), 1.6499999999999999, 0.066000000000000003); checks++;
        client.WriteFieldPhysical("DAC_CTRL", "VBIAS", (3.2999999999999998) + 10000.0);
        AssertNear("DAC_CTRL.VBIAS_CLAMP_HI", client.ReadFieldPhysical("DAC_CTRL", "VBIAS"), 3.2999999999999998, 0.066000000000000003); checks++;
        client.WriteFieldPhysical("DAC_CTRL", "VBIAS", (0) - 10000.0);
        AssertNear("DAC_CTRL.VBIAS_CLAMP_LO", client.ReadFieldPhysical("DAC_CTRL", "VBIAS"), 0, 0.066000000000000003); checks++;
        client.WriteFieldPhysical("DAC_CTRL", "VBIAS", (1.6499999999999999) * 1000.0, unit: "mV");
        AssertNear("DAC_CTRL.VBIAS_SI_MV", client.ReadFieldPhysical("DAC_CTRL", "VBIAS", unit: "mV"), (1.6499999999999999) * 1000.0, (0.066000000000000003) * 1000.0); checks++;
        bool caughtMismatch_DAC_CTRL_VBIAS = false;
        try { client.WriteFieldPhysical("DAC_CTRL", "VBIAS", 1.0, unit: "A"); } catch (ArgumentException) { caughtMismatch_DAC_CTRL_VBIAS = true; }
        if (!caughtMismatch_DAC_CTRL_VBIAS) throw new InvalidOperationException("DAC_CTRL.VBIAS: expected dimensional mismatch!"); checks++;
        // DAC_CTRL.VSTEER (V)
        client.WriteFieldPhysical("DAC_CTRL", "VSTEER", 0);
        AssertNear("DAC_CTRL.VSTEER_MID", client.ReadFieldPhysical("DAC_CTRL", "VSTEER"), 0, 0.40000000000000002); checks++;
        client.WriteFieldPhysical("DAC_CTRL", "VSTEER", (10) + 10000.0);
        AssertNear("DAC_CTRL.VSTEER_CLAMP_HI", client.ReadFieldPhysical("DAC_CTRL", "VSTEER"), 10, 0.40000000000000002); checks++;
        client.WriteFieldPhysical("DAC_CTRL", "VSTEER", (-10) - 10000.0);
        AssertNear("DAC_CTRL.VSTEER_CLAMP_LO", client.ReadFieldPhysical("DAC_CTRL", "VSTEER"), -10, 0.40000000000000002); checks++;
        client.WriteFieldPhysical("DAC_CTRL", "VSTEER", (0) * 1000.0, unit: "mV");
        AssertNear("DAC_CTRL.VSTEER_SI_MV", client.ReadFieldPhysical("DAC_CTRL", "VSTEER", unit: "mV"), (0) * 1000.0, (0.40000000000000002) * 1000.0); checks++;
        bool caughtMismatch_DAC_CTRL_VSTEER = false;
        try { client.WriteFieldPhysical("DAC_CTRL", "VSTEER", 1.0, unit: "A"); } catch (ArgumentException) { caughtMismatch_DAC_CTRL_VSTEER = true; }
        if (!caughtMismatch_DAC_CTRL_VSTEER) throw new InvalidOperationException("DAC_CTRL.VSTEER: expected dimensional mismatch!"); checks++;
        // TEMP_SNS.PA_TEMP (C)
        client.WriteFieldPhysical("TEMP_SNS", "PA_TEMP", 42.5);
        AssertNear("TEMP_SNS.PA_TEMP_MID", client.ReadFieldPhysical("TEMP_SNS", "PA_TEMP"), 42.5, 3.3000000000000003); checks++;
        client.WriteFieldPhysical("TEMP_SNS", "PA_TEMP", (125) + 10000.0);
        AssertNear("TEMP_SNS.PA_TEMP_CLAMP_HI", client.ReadFieldPhysical("TEMP_SNS", "PA_TEMP"), 125, 3.3000000000000003); checks++;
        client.WriteFieldPhysical("TEMP_SNS", "PA_TEMP", (-40) - 10000.0);
        AssertNear("TEMP_SNS.PA_TEMP_CLAMP_LO", client.ReadFieldPhysical("TEMP_SNS", "PA_TEMP"), -40, 3.3000000000000003); checks++;
        // CH0_PHASE_GAIN.PHASE_DEG (deg)
        client.WriteFieldPhysical("CH0_PHASE_GAIN", "PHASE_DEG", 180);
        AssertNear("CH0_PHASE_GAIN.PHASE_DEG_MID", client.ReadFieldPhysical("CH0_PHASE_GAIN", "PHASE_DEG"), 180, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH0_PHASE_GAIN", "PHASE_DEG", (360) + 10000.0);
        AssertNear("CH0_PHASE_GAIN.PHASE_DEG_CLAMP_HI", client.ReadFieldPhysical("CH0_PHASE_GAIN", "PHASE_DEG"), 360, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH0_PHASE_GAIN", "PHASE_DEG", (0) - 10000.0);
        AssertNear("CH0_PHASE_GAIN.PHASE_DEG_CLAMP_LO", client.ReadFieldPhysical("CH0_PHASE_GAIN", "PHASE_DEG"), 0, 7.2000000000000002); checks++;
        // CH0_PHASE_GAIN.ATTEN_DB (dB)
        client.WriteFieldPhysical("CH0_PHASE_GAIN", "ATTEN_DB", 31.75);
        AssertNear("CH0_PHASE_GAIN.ATTEN_DB_MID", client.ReadFieldPhysical("CH0_PHASE_GAIN", "ATTEN_DB"), 31.75, 1.27); checks++;
        client.WriteFieldPhysical("CH0_PHASE_GAIN", "ATTEN_DB", (63.5) + 10000.0);
        AssertNear("CH0_PHASE_GAIN.ATTEN_DB_CLAMP_HI", client.ReadFieldPhysical("CH0_PHASE_GAIN", "ATTEN_DB"), 63.5, 1.27); checks++;
        client.WriteFieldPhysical("CH0_PHASE_GAIN", "ATTEN_DB", (0) - 10000.0);
        AssertNear("CH0_PHASE_GAIN.ATTEN_DB_CLAMP_LO", client.ReadFieldPhysical("CH0_PHASE_GAIN", "ATTEN_DB"), 0, 1.27); checks++;
        // CH1_PHASE_GAIN.PHASE_DEG (deg)
        client.WriteFieldPhysical("CH1_PHASE_GAIN", "PHASE_DEG", 180);
        AssertNear("CH1_PHASE_GAIN.PHASE_DEG_MID", client.ReadFieldPhysical("CH1_PHASE_GAIN", "PHASE_DEG"), 180, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH1_PHASE_GAIN", "PHASE_DEG", (360) + 10000.0);
        AssertNear("CH1_PHASE_GAIN.PHASE_DEG_CLAMP_HI", client.ReadFieldPhysical("CH1_PHASE_GAIN", "PHASE_DEG"), 360, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH1_PHASE_GAIN", "PHASE_DEG", (0) - 10000.0);
        AssertNear("CH1_PHASE_GAIN.PHASE_DEG_CLAMP_LO", client.ReadFieldPhysical("CH1_PHASE_GAIN", "PHASE_DEG"), 0, 7.2000000000000002); checks++;
        // CH1_PHASE_GAIN.ATTEN_DB (dB)
        client.WriteFieldPhysical("CH1_PHASE_GAIN", "ATTEN_DB", 31.75);
        AssertNear("CH1_PHASE_GAIN.ATTEN_DB_MID", client.ReadFieldPhysical("CH1_PHASE_GAIN", "ATTEN_DB"), 31.75, 1.27); checks++;
        client.WriteFieldPhysical("CH1_PHASE_GAIN", "ATTEN_DB", (63.5) + 10000.0);
        AssertNear("CH1_PHASE_GAIN.ATTEN_DB_CLAMP_HI", client.ReadFieldPhysical("CH1_PHASE_GAIN", "ATTEN_DB"), 63.5, 1.27); checks++;
        client.WriteFieldPhysical("CH1_PHASE_GAIN", "ATTEN_DB", (0) - 10000.0);
        AssertNear("CH1_PHASE_GAIN.ATTEN_DB_CLAMP_LO", client.ReadFieldPhysical("CH1_PHASE_GAIN", "ATTEN_DB"), 0, 1.27); checks++;
        // CH2_PHASE_GAIN.PHASE_DEG (deg)
        client.WriteFieldPhysical("CH2_PHASE_GAIN", "PHASE_DEG", 180);
        AssertNear("CH2_PHASE_GAIN.PHASE_DEG_MID", client.ReadFieldPhysical("CH2_PHASE_GAIN", "PHASE_DEG"), 180, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH2_PHASE_GAIN", "PHASE_DEG", (360) + 10000.0);
        AssertNear("CH2_PHASE_GAIN.PHASE_DEG_CLAMP_HI", client.ReadFieldPhysical("CH2_PHASE_GAIN", "PHASE_DEG"), 360, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH2_PHASE_GAIN", "PHASE_DEG", (0) - 10000.0);
        AssertNear("CH2_PHASE_GAIN.PHASE_DEG_CLAMP_LO", client.ReadFieldPhysical("CH2_PHASE_GAIN", "PHASE_DEG"), 0, 7.2000000000000002); checks++;
        // CH2_PHASE_GAIN.ATTEN_DB (dB)
        client.WriteFieldPhysical("CH2_PHASE_GAIN", "ATTEN_DB", 31.75);
        AssertNear("CH2_PHASE_GAIN.ATTEN_DB_MID", client.ReadFieldPhysical("CH2_PHASE_GAIN", "ATTEN_DB"), 31.75, 1.27); checks++;
        client.WriteFieldPhysical("CH2_PHASE_GAIN", "ATTEN_DB", (63.5) + 10000.0);
        AssertNear("CH2_PHASE_GAIN.ATTEN_DB_CLAMP_HI", client.ReadFieldPhysical("CH2_PHASE_GAIN", "ATTEN_DB"), 63.5, 1.27); checks++;
        client.WriteFieldPhysical("CH2_PHASE_GAIN", "ATTEN_DB", (0) - 10000.0);
        AssertNear("CH2_PHASE_GAIN.ATTEN_DB_CLAMP_LO", client.ReadFieldPhysical("CH2_PHASE_GAIN", "ATTEN_DB"), 0, 1.27); checks++;
        // CH3_PHASE_GAIN.PHASE_DEG (deg)
        client.WriteFieldPhysical("CH3_PHASE_GAIN", "PHASE_DEG", 180);
        AssertNear("CH3_PHASE_GAIN.PHASE_DEG_MID", client.ReadFieldPhysical("CH3_PHASE_GAIN", "PHASE_DEG"), 180, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH3_PHASE_GAIN", "PHASE_DEG", (360) + 10000.0);
        AssertNear("CH3_PHASE_GAIN.PHASE_DEG_CLAMP_HI", client.ReadFieldPhysical("CH3_PHASE_GAIN", "PHASE_DEG"), 360, 7.2000000000000002); checks++;
        client.WriteFieldPhysical("CH3_PHASE_GAIN", "PHASE_DEG", (0) - 10000.0);
        AssertNear("CH3_PHASE_GAIN.PHASE_DEG_CLAMP_LO", client.ReadFieldPhysical("CH3_PHASE_GAIN", "PHASE_DEG"), 0, 7.2000000000000002); checks++;
        // CH3_PHASE_GAIN.ATTEN_DB (dB)
        client.WriteFieldPhysical("CH3_PHASE_GAIN", "ATTEN_DB", 31.75);
        AssertNear("CH3_PHASE_GAIN.ATTEN_DB_MID", client.ReadFieldPhysical("CH3_PHASE_GAIN", "ATTEN_DB"), 31.75, 1.27); checks++;
        client.WriteFieldPhysical("CH3_PHASE_GAIN", "ATTEN_DB", (63.5) + 10000.0);
        AssertNear("CH3_PHASE_GAIN.ATTEN_DB_CLAMP_HI", client.ReadFieldPhysical("CH3_PHASE_GAIN", "ATTEN_DB"), 63.5, 1.27); checks++;
        client.WriteFieldPhysical("CH3_PHASE_GAIN", "ATTEN_DB", (0) - 10000.0);
        AssertNear("CH3_PHASE_GAIN.ATTEN_DB_CLAMP_LO", client.ReadFieldPhysical("CH3_PHASE_GAIN", "ATTEN_DB"), 0, 1.27); checks++;
        return checks;
    }
}
// -----------------------------------------------------------------------------
// Verify Schema Hash Against FPGA Bitstream
// CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
// -----------------------------------------------------------------------------
