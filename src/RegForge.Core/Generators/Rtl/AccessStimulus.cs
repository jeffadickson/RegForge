using System.Text;
using RegForge.Core.Model;

namespace RegForge.Core.Generators.Rtl;

/// <summary>Exercise the primary register port independently of optional adapter instances.</summary>
internal static class AccessStimulus
{
    // Walk occupied intervals backwards. Avoid both a shift by 64 and an
    // exhaustive search through a sparse address space or a large RAM.
    internal static ulong? Hole(RegisterBlock block)
    {
        ulong stride = block.AddrStride;
        ulong last = ulong.MaxValue >> (64 - block.AddrWidth);
        ulong candidate = last - last % stride;
        foreach (var word in block.Registers.OrderByDescending(r => r.Offset))
        {
            if (word.Offset > candidate) continue;
            ulong words = word.Kind == RegisterKind.MemWindow ? (ulong)Math.Max(1, word.MemDepth) : 1;
            if ((candidate - word.Offset) / stride >= words) return candidate;
            if (word.Offset < stride) return null;
            candidate = word.Offset - stride;
        }
        return candidate;
    }

    internal static void Append(StringBuilder sb, RegisterBlock block, string reset, string asserted, string released)
    {
        int aw = block.AddrWidth, dw = block.DataWidth;
        void Emit(string line) => sb.AppendLine("        " + line);
        void Reset(string level)
        {
            Emit("@(negedge clk);");
            Emit($"{reset} = {level};");
            foreach (var domain in block.ClockDomains) Emit($"{domain.ResetName} = {level};");
            Emit("repeat (6) @(posedge clk);");
        }
        void Read(RegisterDef word, string prefix = "ACCESS")
        {
            Emit($"bus_read({aw}'h{word.Offset:X}, rd_val, err_flag);");
            Emit($"check_eq(\"{prefix}_{word.Name}\", err_flag, {dw}'d0);");
        }
        void Write(ulong offset, ulong value, string label, int error = 0)
        {
            Emit($"bus_write({aw}'h{offset:X}, {dw}'h{value:X}, {{{block.ByteWidth}{{1'b1}}}}, err_flag);");
            Emit($"check_eq(\"{label}\", err_flag, {dw}'d{error});");
        }

        // Let the monitor retire the last response before clearing sticky
        // errors and lock state left by the directed fault scenarios.
        Emit("// Primary-port access checks");
        Emit("repeat (2) @(posedge clk);");
        Reset(asserted);
        Reset(released);
        foreach (var word in block.Registers.OrderBy(r => r.Offset))
        {
            // External responders, guarded words and indirect windows need
            // their own protocol. Never assume live data equals reset data.
            if (word.IsExternal || word.Indirect != null || word.ReadCondition != null ||
                !string.IsNullOrEmpty(word.AliasOf) ||
                word.Kind is RegisterKind.MemWindow or RegisterKind.FifoRx or RegisterKind.FifoTx or RegisterKind.FifoBi)
                continue;
            if (word.IsLockRegister || word.HasSwReadableFields) Read(word);
        }

        if (Hole(block) is ulong hole)
        {
            Write(hole, 0, "UNMAPPED_WRITE_ERR", 1);
            if (block.AutoHealth)
            {
                var flags = block.Registers.First(r => r.Name == "RF_HEALTH_FLAGS");
                Read(flags, "FAULT");
                Emit($"check_eq(\"DECODE_STICKY\", rd_val & {dw}'h80, {dw}'h80);");
                Read(block.Registers.First(r => r.Name == "RF_FAULT_ADDR"), "FAULT");
                Emit($"check_eq(\"DECODE_ADDR\", rd_val, {dw}'h{hole:X});");
                Write(flags.Offset, 0x80, "CLEAR_BUS_FAULT");
                Read(flags, "CLEARED");
                Emit($"check_eq(\"DECODE_CLEARED\", rd_val & {dw}'h80, {dw}'d0);");
            }
        }
        if (block.AutoHealth && block.Registers.FirstOrDefault(r => r.Name == "RF_SCRUB_CTRL") is { } scrub)
        {
            // Set enable without asserting the force-scrub pulse.
            Write(scrub.Offset, 1, "SCRUB_ENABLE");
            Read(scrub, "ENABLED");
            Emit($"check_eq(\"SCRUB_ENABLED\", rd_val & {dw}'d1, {dw}'d1);");
        }
    }
}
