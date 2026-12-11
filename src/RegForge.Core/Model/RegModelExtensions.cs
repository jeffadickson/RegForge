namespace RegForge.Core.Model;

/// <summary>
/// C# 15 / .NET 11 <c>extension</c> members providing strongly-typed structural queries and
/// address-space helpers over <see cref="RegisterBlock"/> and <see cref="RegisterDef"/>.
/// </summary>
public static class RegModelExtensions
{
    extension(RegisterBlock block)
    {
        /// <summary>Returns the full bitmask valid for <see cref="RegisterBlock.DataWidth"/> bits.</summary>
        public ulong DataMask => block.DataWidth >= 64 ? ulong.MaxValue : (1UL << block.DataWidth) - 1UL;

        /// <summary>Total addressable byte span covered by all registers and burst memory windows.</summary>
        public ulong TotalByteSpan => block.Registers.Count == 0
            ? 0UL
            : block.Registers.Max(r => r.Offset + r.ByteSpan(block.AddrStride));

        /// <summary>True if the block contains any hardware FIFO register (TX, RX, or Bidirectional).</summary>
        public bool HasAnyFifo => block.Registers.Any(r => r.Kind is RegisterKind.FifoTx or RegisterKind.FifoRx or RegisterKind.FifoBi);

        /// <summary>True if the block contains any burst-accessible memory window.</summary>
        public bool HasAnyMemWindow => block.Registers.Any(r => r.Kind == RegisterKind.MemWindow);
    }

    extension(RegisterDef reg)
    {
        /// <summary>Returns the byte span consumed by this register (1 stride for scalar, MemDepth * stride for MemWindow).</summary>
        public ulong ByteSpan(ulong stride) =>
            reg.Kind == RegisterKind.MemWindow ? (ulong)Math.Max(1, reg.MemDepth) * stride : stride;

        /// <summary>True when this register is backed by dedicated external/FIFO/memory-window hardware ports rather than internal flops.</summary>
        public bool IsSpecialPortBacked =>
            reg.IsExternal || reg.Kind != RegisterKind.Standard;
    }
}
