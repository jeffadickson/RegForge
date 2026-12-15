namespace RegForge.Hse;

public sealed record PingResult(
    byte ProtoVersion,
    byte DataBytes,
    byte Flags,
    uint SchemaHash,
    bool SchemaMatchesManifest);

public sealed record HealthTelemetry(
    byte Flags,
    byte ParityErrors,
    byte SecdedSbe,
    byte SecdedDbe,
    byte TmrMismatches,
    byte LockErrors,
    byte ShadowErrors,
    byte BusErrors)
{
    public bool IsHealthy => (Flags & 0x7F) == 0;
}

/// <summary>
/// High-level C# Ground Support Equipment (HSE/GSE) client that dynamically loads a RegForge .regmap.json
/// and communicates with FPGA hardware (or InMemorySimTransport) over the checked RFGP v1 packet protocol.
/// </summary>
public sealed class RegForgeClient : IDisposable
{
    private readonly IRfgpTransport _transport;
    private byte _seq;

    public RegMapManifest Manifest { get; }
    public event Action<string, byte[], byte[]>? OnPacketExchange;

    /// <summary>Timeout per transport attempt, in milliseconds.</summary>
    public int TimeoutMs { get; }

    /// <summary>Own the transport and allow one second per attempt.</summary>
    public RegForgeClient(RegMapManifest manifest, IRfgpTransport transport)
        : this(manifest, transport, 1000) { }

    /// <summary>Own the transport with a positive timeout in milliseconds for each attempt.</summary>
    public RegForgeClient(RegMapManifest manifest, IRfgpTransport transport, int timeoutMs)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutMs);
        TimeoutMs = timeoutMs;
        Manifest = manifest;
        _transport = transport;
    }

    public static RegForgeClient FromManifestFile(string regmapJsonPath, IRfgpTransport transport) =>
        new(RegMapManifest.LoadFromFile(regmapJsonPath), transport);

    public PingResult Ping()
    {
        var resp = SendCommand(RfgpCommand.Ping, ReadOnlySpan<byte>.Empty);
        EnsureOk(resp, "PING", 8);
        uint hash = BitConverter.ToUInt32(resp.Payload, 4);
        return new PingResult(resp.Payload[1], resp.Payload[2], resp.Payload[3], hash, hash == Manifest.SchemaHash);
    }

    public HealthTelemetry ReadHealth()
    {
        var resp = SendCommand(RfgpCommand.Health, ReadOnlySpan<byte>.Empty);
        EnsureOk(resp, "HEALTH", 9);
        return new HealthTelemetry(
            resp.Payload[1], resp.Payload[2], resp.Payload[3], resp.Payload[4],
            resp.Payload[5], resp.Payload[6], resp.Payload[7], resp.Payload[8]);
    }

    public ulong ReadRaw(ulong offset)
    {
        var payload = BitConverter.GetBytes(checked((uint)offset));
        var resp = SendCommand(RfgpCommand.ReadReg, payload);
        EnsureOk(resp, $"READ 0x{offset:X}", 1 + Manifest.ByteWidth);
        return RfgpProtocol.UnpackWord(resp.Payload.AsSpan(1, Manifest.ByteWidth), Manifest.ByteWidth, Manifest.IsBigEndian);
    }

    public void WriteRaw(ulong offset, ulong value, byte wstrb = 0xFF)
    {
        var payload = new byte[5 + Manifest.ByteWidth];
        BitConverter.GetBytes(checked((uint)offset)).CopyTo(payload, 0);
        payload[4] = wstrb;
        RfgpProtocol.PackWord(value, payload.AsSpan(5, Manifest.ByteWidth), Manifest.ByteWidth, Manifest.IsBigEndian);
        var resp = SendCommand(RfgpCommand.WriteReg, payload);
        EnsureOk(resp, $"WRITE 0x{offset:X}");
    }

    public ulong RmwRaw(ulong offset, ulong mask, ulong value)
    {
        int bw = Manifest.ByteWidth;
        var payload = new byte[4 + 2 * bw];
        BitConverter.GetBytes(checked((uint)offset)).CopyTo(payload, 0);
        RfgpProtocol.PackWord(mask, payload.AsSpan(4, bw), bw, Manifest.IsBigEndian);
        RfgpProtocol.PackWord(value, payload.AsSpan(4 + bw, bw), bw, Manifest.IsBigEndian);
        var resp = SendCommand(RfgpCommand.RmwReg, payload);
        EnsureOk(resp, $"RMW 0x{offset:X}", 1 + Manifest.ByteWidth);
        return RfgpProtocol.UnpackWord(resp.Payload.AsSpan(1, bw), bw, Manifest.IsBigEndian);
    }

    public ulong[] BurstRead(ulong offset, byte count, bool increment = true)
    {
        ArgumentOutOfRangeException.ThrowIfZero(count);
        var payload = new byte[6];
        BitConverter.GetBytes(checked((uint)offset)).CopyTo(payload, 0);
        payload[4] = count;
        payload[5] = (byte)(increment ? 1 : 0);
        var resp = SendCommand(RfgpCommand.BurstRead, payload);
        EnsureOk(resp, $"BURST_READ 0x{offset:X} x{count}", 1 + count * Manifest.ByteWidth);
        var result = new ulong[count];
        for (int i = 0; i < count; i++)
            result[i] = RfgpProtocol.UnpackWord(resp.Payload.AsSpan(1 + i * Manifest.ByteWidth, Manifest.ByteWidth), Manifest.ByteWidth, Manifest.IsBigEndian);
        return result;
    }

    private ulong SelectMember(string name, int index)
    {
        var port = Manifest.GetRegister(name);
        var route = port.Indirect ?? throw new ArgumentException($"Register '{name}' has no bank.", nameof(name));
        if (index < 0 || index >= route.Count) throw new ArgumentOutOfRangeException(nameof(index));
        WriteRaw(route.Offset, (ulong)index << route.Shift);
        return port.Offset;
    }

    /// <summary>Write the dedicated selector, then read the data port. Serialize other bus masters externally.</summary>
    public ulong ReadIndexed(string name, int index) => ReadRaw(SelectMember(name, index));

    /// <summary>Write the dedicated selector and data port as two ordered bus operations.</summary>
    public void WriteIndexed(string name, int index, ulong value, byte wstrb = 0xFF) =>
        WriteRaw(SelectMember(name, index), value, wstrb);

    public ulong ReadRegister(string regName) => ReadRaw(Manifest.GetRegister(regName).Offset);

    public void WriteRegister(string regName, ulong value, bool autoUnlock = false)
    {
        var reg = Manifest.GetRegister(regName);
        if (autoUnlock && !string.IsNullOrEmpty(reg.Lock))
            Unlock(reg.Lock);

        if (reg.Hardening.Equals("shadow", StringComparison.OrdinalIgnoreCase))
        {
            WriteRaw(reg.Offset, value);
            WriteRaw(reg.Offset, value);
        }
        else
        {
            WriteRaw(reg.Offset, value);
        }
    }

    /// <summary>
    /// Masked bit-level register update: uses single-write atomic upper-half write mask when supported by hardware,
    /// otherwise uses hardware-atomic RFGP CMD_RMW (or shadowed dual-write).
    /// </summary>
    public void WriteRegisterMasked(string regName, ulong mask, ulong value, bool autoUnlock = false)
    {
        var reg = Manifest.GetRegister(regName);
        if (autoUnlock && !string.IsNullOrEmpty(reg.Lock))
            Unlock(reg.Lock);

        if (reg.UsesUpperHalfWriteMask)
        {
            int half = reg.Width / 2;
            ulong loMask = (1UL << half) - 1UL;
            ulong m = mask & loMask;
            WriteRaw(reg.Offset, (m << half) | (value & m));
        }
        else if (reg.Hardening.Equals("shadow", StringComparison.OrdinalIgnoreCase))
        {
            ulong cur = ReadRaw(reg.Offset);
            ulong next = (cur & ~mask) | (value & mask);
            WriteRaw(reg.Offset, next);
            WriteRaw(reg.Offset, next);
        }
        else
        {
            RmwRaw(reg.Offset, mask, value);
        }
    }

    public ulong ReadField(string regName, string fieldName)
    {
        var reg = Manifest.GetRegister(regName);
        var field = reg.GetField(fieldName);
        return field.Extract(ReadRaw(reg.Offset));
    }

    public void WriteField(string regName, string fieldName, ulong fieldValue, bool autoUnlock = false)
    {
        var reg = Manifest.GetRegister(regName);
        var field = reg.GetField(fieldName);
        WriteRegisterMasked(regName, field.Mask, (fieldValue & field.RawMask) << field.Lsb, autoUnlock);
    }

    /// <summary>Reads a calibrated field directly in physical units (with optional SI prefix conversion, e.g. unit: "mV").</summary>
    public double ReadFieldPhysical(string regName, string fieldName, string? unit = null)
    {
        var reg = Manifest.GetRegister(regName);
        var field = reg.GetField(fieldName);
        return field.RawToPhysical(field.Extract(ReadRaw(reg.Offset)), unit);
    }

    /// <summary>Writes a calibrated field from physical units with SI prefix conversion &amp; automatic saturation clamping (zero wraparound!).</summary>
    public void WriteFieldPhysical(string regName, string fieldName, double physValue, string? unit = null, bool autoUnlock = false)
    {
        var reg = Manifest.GetRegister(regName);
        var field = reg.GetField(fieldName);
        WriteField(regName, fieldName, field.PhysicalToRaw(physValue, unit), autoUnlock);
    }

    public void Unlock(string lockName)
    {
        var lk = Manifest.GetLock(lockName);
        if (lk.Mode.Equals("lockuntilreset", StringComparison.OrdinalIgnoreCase)) return;
        foreach (ulong key in lk.Keys)
            WriteRaw(lk.Offset, key);
    }

    public void LockUntilReset(string lockName)
    {
        var lk = Manifest.GetLock(lockName);
        WriteRaw(lk.Offset, 0);
    }

    /// <summary>Stage all registers in a multi-register CDC mailbox group and write the commit register last.</summary>
    public void SendMailboxGroup(string groupName, IReadOnlyDictionary<string, ulong> registerValues)
    {
        var members = Manifest.Registers
            .Where(r => string.Equals(r.MailboxGroup, groupName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.Offset)
            .ToList();
        if (members.Count == 0)
            throw new KeyNotFoundException($"Mailbox group '{groupName}' not found in manifest '{Manifest.Name}'.");
        var commit = members.FirstOrDefault(m => m.MailboxCommit) ?? members[^1];
        foreach (var m in members.Where(x => x != commit))
        {
            if (registerValues.TryGetValue(m.Name, out ulong v))
                WriteRaw(m.Offset, v);
        }
        ulong commitVal = registerValues.TryGetValue(commit.Name, out ulong cv) ? cv : commit.ResetValue;
        WriteRaw(commit.Offset, commitVal);
    }

    public Dictionary<string, ulong> DumpAll()
    {
        var map = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in Manifest.Registers)
            map[r.Name] = ReadRaw(r.Offset);
        return map;
    }

    /// <summary>Trigger an immediate on-demand hardware ECC/TMR scrub sweep via RF_SCRUB_CTRL.SCRUB_FORCE.</summary>
    public void TriggerEccScrub(bool keepAutoScrubEnabled = true)
    {
        var scrubReg = Manifest.GetRegister("RF_SCRUB_CTRL");
        ulong cmd = (keepAutoScrubEnabled ? 1UL : 0UL) | 2UL; // bit0=SCRUB_EN, bit1=SCRUB_FORCE
        WriteRaw(scrubReg.Offset, cmd);
    }

    /// <summary>Compare a live register dump against a baseline snapshot and return changed registers.</summary>
    public Dictionary<string, (ulong Expected, ulong Actual)> DiffAgainstSnapshot(IReadOnlyDictionary<string, ulong> baseline)
    {
        var diffs = new Dictionary<string, (ulong Expected, ulong Actual)>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in baseline)
        {
            ulong live = ReadRegister(kv.Key);
            if (live != kv.Value)
                diffs[kv.Key] = (kv.Value, live);
        }
        return diffs;
    }

    private RfgpFrame SendCommand(RfgpCommand cmd, ReadOnlySpan<byte> payload)
    {
        byte seq = ++_seq;
        byte[] tx = RfgpProtocol.EncodeFrame(seq, cmd, payload, isResponse: false);
        byte[] rx = _transport.ExchangeFrame(tx, TimeoutMs);
        OnPacketExchange?.Invoke(cmd.ToString(), tx, rx);
        var frame = RfgpProtocol.DecodeFrame(rx);
        if (frame.VerFlags != (RfgpProtocol.ResponseFlag | RfgpProtocol.ProtoVer) || frame.Command != cmd)
            throw new InvalidDataException($"Expected an RFGP v1 response to {cmd}.");
        if (frame.Seq != seq)
            throw new InvalidDataException($"RFGP sequence mismatch: sent {seq}, got {frame.Seq}.");
        return frame;
    }

    private static void EnsureOk(RfgpFrame resp, string op, int expectedBytes = 1)
    {
        if (resp.Payload.Length == 0)
            throw new InvalidDataException($"Empty RFGP response payload for {op}.");
        var st = (RfgpStatus)resp.Payload[0];
        if (st != RfgpStatus.Ok)
            throw new InvalidOperationException($"RFGP {op} failed with status {st} (0x{resp.Payload[0]:X2}).");
        if (resp.Payload.Length != expectedBytes)
            throw new InvalidDataException($"RFGP {op} expected {expectedBytes} response bytes, got {resp.Payload.Length}.");
    }

    public void Dispose() => _transport.Dispose();
}
