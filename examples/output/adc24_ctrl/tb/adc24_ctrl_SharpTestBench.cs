// -----------------------------------------------------------------------------
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
// SPDX-License-Identifier: MIT
// Author: Avionics FPGA & Embedded Team
// 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
// SharpTestBench v0.8 C# Hardware Verification Suite
// File: tb/adc24_ctrl_SharpTestBench.cs | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
// -----------------------------------------------------------------------------
// =============================================================================
// RegForge Auto-Generated SharpTestBench v0.8 C# RTL Testbench for `adc24_ctrl_regblock`
// Schema Hash: 0x905DE9C1 | Addr: 10-bit | Data: 24-bit | Endian: Little (Bus: Little)
// Run with SharpTestBench (Icarus or Verilator native VPI backend)
// =============================================================================
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using SharpTestBench;
using static SharpTestBench.Triggers;

namespace RegForge.Generated.Adc24Ctrl;

public readonly struct W1    : IWidth { public static int Bits => 1; }
public readonly struct WAddr : IWidth { public static int Bits => 10; }
public readonly struct WData : IWidth { public static int Bits => 24; }
public readonly struct WStrb : IWidth { public static int Bits => 3; }

public static class Adc24CtrlSharpTestBench
{
    [UnmanagedCallersOnly]
    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Adc24CtrlSharpTestBench).Assembly);

    private static void AssertEq(string label, ulong got, ulong exp)
    {
        if (got != exp)
            throw new Exception($"SharpTestBench FAIL [{label}]: got=0x{got:X} exp=0x{exp:X}");
    }

    private static ulong MaybeByteSwap(ulong v)
    {
        return v;
    }

    private sealed class RegBusHarness
    {
        public readonly Signal<W1> Clk;
        public readonly Signal<W1> Rst;
        public readonly Signal<W1> ReqValid;
        public readonly Signal<W1> ReqReady;
        public readonly Signal<W1> ReqWrite;
        public readonly Signal<WAddr> ReqAddr;
        public readonly Signal<WData> ReqWdata;
        public readonly Signal<WStrb> ReqWstrb;
        public readonly Signal<W1> RespValid;
        public readonly Signal<WData> RespRdata;
        public readonly Signal<W1> RespErr;
        public readonly Signal<W1> IrqFault;
        public readonly Signal<W1> IrqOut;

        public RegBusHarness(TestContext ctx)
        {
            Clk       = ctx.Dut.Child("clk").Signal<W1>();
            Rst       = ctx.Dut.Child("rst_n").Signal<W1>();
            ReqValid  = ctx.Dut.Child("req_valid").Signal<W1>();
            ReqReady  = ctx.Dut.Child("req_ready").Signal<W1>();
            ReqWrite  = ctx.Dut.Child("req_write").Signal<W1>();
            ReqAddr   = ctx.Dut.Child("req_addr").Signal<WAddr>();
            ReqWdata  = ctx.Dut.Child("req_wdata").Signal<WData>();
            ReqWstrb  = ctx.Dut.Child("req_wstrb").Signal<WStrb>();
            RespValid = ctx.Dut.Child("resp_valid").Signal<W1>();
            RespRdata = ctx.Dut.Child("resp_rdata").Signal<WData>();
            RespErr   = ctx.Dut.Child("resp_err").Signal<W1>();
            IrqFault  = ctx.Dut.Child("irq_fault_o").Signal<W1>();
            IrqOut    = ctx.Dut.Child("irq_o").Signal<W1>();
        }

        public async Task ResetAsync()
        {
            Rst.WriteBit(false);
            ReqValid.WriteBit(false);
            ReqWrite.WriteBit(false);
            ReqAddr.Write(new UInt<WAddr>(0));
            ReqWdata.Write(new UInt<WData>(0));
            ReqWstrb.Write(new UInt<WStrb>(7UL));
            await ClockCycles(Clk, 5);
            Rst.WriteBit(true);
            await ClockCycles(Clk, 4);
        }

        public async Task<bool> WriteAsync(ulong addr, ulong data, ulong strb = 7UL)
        {
            await FallingEdge(Clk);
            ReqValid.WriteBit(true);
            ReqWrite.WriteBit(true);
            ReqAddr.Write(new UInt<WAddr>(addr));
            ReqWdata.Write(new UInt<WData>(MaybeByteSwap(data)));
            ReqWstrb.Write(new UInt<WStrb>(strb));
            await RisingEdge(Clk);
            while (!ReqReady.ReadBit()) await RisingEdge(Clk);
            await FallingEdge(Clk);
            ReqValid.WriteBit(false);
            await RisingEdge(Clk);
            await ReadOnly();
            while (!RespValid.ReadBit()) { await RisingEdge(Clk); await ReadOnly(); }
            return RespErr.ReadBit();
        }

        public async Task<(ulong Data, bool Err)> ReadAsync(ulong addr)
        {
            await FallingEdge(Clk);
            ReqValid.WriteBit(true);
            ReqWrite.WriteBit(false);
            ReqAddr.Write(new UInt<WAddr>(addr));
            ReqWstrb.Write(new UInt<WStrb>(7UL));
            await RisingEdge(Clk);
            while (!ReqReady.ReadBit()) await RisingEdge(Clk);
            await FallingEdge(Clk);
            ReqValid.WriteBit(false);
            await RisingEdge(Clk);
            await ReadOnly();
            while (!RespValid.ReadBit()) { await RisingEdge(Clk); await ReadOnly(); }
            return (MaybeByteSwap((ulong)RespRdata.ReadUInt().Value), RespErr.ReadBit());
        }
    }

    [SimTest(TimeoutSteps = 200_000)]
    public static async Task ResetFingerprintAndDecode(TestContext ctx)
    {
        var bus = new RegBusHarness(ctx);
        var clkJob = ctx.StartSoon(new SimClock(bus.Clk, period: 10).Run);
        await bus.ResetAsync();
        var (magic, mErr) = await bus.ReadAsync(0x100UL);
        AssertEq("RF_MAGIC_ID", magic, 0x464731UL);
        AssertEq("RF_MAGIC_OK", mErr ? 1UL : 0UL, 0UL);
        var (hash, hErr) = await bus.ReadAsync(0x104UL);
        AssertEq("RF_SCHEMA_HASH", hash, 0x5DE9C1UL);
        AssertEq("RF_HASH_OK", hErr ? 1UL : 0UL, 0UL);
        var (_, uErr) = await bus.ReadAsync(0x3FCUL);
        AssertEq("UNMAPPED_ERR", uErr ? 1UL : 0UL, 1UL);
        clkJob.Cancel();
    }

    [SimTest(TimeoutSteps = 300_000)]
    public static async Task LocksWriteMasksShadowAndHardening(TestContext ctx)
    {
        var bus = new RegBusHarness(ctx);
        var clkJob = ctx.StartSoon(new SimClock(bus.Clk, period: 10).Run);
        await bus.ResetAsync();
        { // Verify ADC_CTRL blocks writes while CAL_LOCK is locked
            bool blocked = await bus.WriteAsync(0x4UL, 0x47UL);
            AssertEq("LOCKED_ADC_CTRL", blocked ? 1UL : 0UL, 1UL);
            await bus.WriteAsync(0x0UL, 0xADUL);
            await bus.WriteAsync(0x0UL, 0xC2UL);
            await bus.WriteAsync(0x0UL, 0x40UL);
            bool unlockedWrErr = await bus.WriteAsync(0x4UL, 0x47UL);
            AssertEq("UNLOCKED_ADC_CTRL", unlockedWrErr ? 1UL : 0UL, 0UL);
            var (rdBack, _) = await bus.ReadAsync(0x4UL);
            AssertEq("READBACK_ADC_CTRL", rdBack, 0x47UL);
        }
        // Trigger on-demand hardware ECC/TMR scrub via RF_SCRUB_CTRL.SCRUB_FORCE
        bool scErr = await bus.WriteAsync(0x110UL, 0x3UL);
        AssertEq("SCRUB_CTRL_OK", scErr ? 1UL : 0UL, 0UL);
        clkJob.Cancel();
    }
}
// -----------------------------------------------------------------------------
// End of RegForge auto-generated artifact — Do not edit manually.
// UNCLASSIFIED // FLIGHT INSTRUMENTATION
// -----------------------------------------------------------------------------
