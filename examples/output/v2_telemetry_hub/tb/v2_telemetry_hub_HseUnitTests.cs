// -----------------------------------------------------------------------------
// DO-254 DAL-B SHARED LIBRARY
// Copyright (c) 2026 RegForge Aerospace Systems
// SPDX-License-Identifier: MIT
// File: tb/v2_telemetry_hub_HseUnitTests.cs | Block: v2_telemetry_hub v2.0.0 | Schema: 0xF450C57F
// -----------------------------------------------------------------------------
// Auto-generated C# RegForge.Hse Physical-Unit Conversion Verification Suite
using System;
using RegForge.Hse;

namespace RegForge.GeneratedTests;

public static class V2TelemetryHubHseUnitTests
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
        // CAL_SCALE.COEFF (gain)
        client.WriteFieldPhysical("CAL_SCALE", "COEFF", 32767.999992370605);
        AssertNear("CAL_SCALE.COEFF_MID", client.ReadFieldPhysical("CAL_SCALE", "COEFF"), 32767.999992370605, 1310.7199996948243); checks++;
        client.WriteFieldPhysical("CAL_SCALE", "COEFF", (65535.999984741211) + 10000.0);
        AssertNear("CAL_SCALE.COEFF_CLAMP_HI", client.ReadFieldPhysical("CAL_SCALE", "COEFF"), 65535.999984741211, 1310.7199996948243); checks++;
        client.WriteFieldPhysical("CAL_SCALE", "COEFF", (0) - 10000.0);
        AssertNear("CAL_SCALE.COEFF_CLAMP_LO", client.ReadFieldPhysical("CAL_SCALE", "COEFF"), 0, 1310.7199996948243); checks++;
        // CH0_CTRL.GAIN (dB)
        client.WriteFieldPhysical("CH0_CTRL", "GAIN", 5.0250000000000004);
        AssertNear("CH0_CTRL.GAIN_MID", client.ReadFieldPhysical("CH0_CTRL", "GAIN"), 5.0250000000000004, 0.19899999999999998); checks++;
        client.WriteFieldPhysical("CH0_CTRL", "GAIN", (10) + 10000.0);
        AssertNear("CH0_CTRL.GAIN_CLAMP_HI", client.ReadFieldPhysical("CH0_CTRL", "GAIN"), 10, 0.19899999999999998); checks++;
        client.WriteFieldPhysical("CH0_CTRL", "GAIN", (0.050000000000000003) - 10000.0);
        AssertNear("CH0_CTRL.GAIN_CLAMP_LO", client.ReadFieldPhysical("CH0_CTRL", "GAIN"), 0.050000000000000003, 0.19899999999999998); checks++;
        // CH1_CTRL.GAIN (dB)
        client.WriteFieldPhysical("CH1_CTRL", "GAIN", 5.0250000000000004);
        AssertNear("CH1_CTRL.GAIN_MID", client.ReadFieldPhysical("CH1_CTRL", "GAIN"), 5.0250000000000004, 0.19899999999999998); checks++;
        client.WriteFieldPhysical("CH1_CTRL", "GAIN", (10) + 10000.0);
        AssertNear("CH1_CTRL.GAIN_CLAMP_HI", client.ReadFieldPhysical("CH1_CTRL", "GAIN"), 10, 0.19899999999999998); checks++;
        client.WriteFieldPhysical("CH1_CTRL", "GAIN", (0.050000000000000003) - 10000.0);
        AssertNear("CH1_CTRL.GAIN_CLAMP_LO", client.ReadFieldPhysical("CH1_CTRL", "GAIN"), 0.050000000000000003, 0.19899999999999998); checks++;
        return checks;
    }
}
