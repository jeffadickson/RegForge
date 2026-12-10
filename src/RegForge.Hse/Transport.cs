using System.Net.Sockets;

namespace RegForge.Hse;

public interface IRfgpTransport : IDisposable
{
    byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000);
}

/// <summary>
/// TCP/Network UART bridge transport (connects to ser2net, FPGA UART-over-TCP, or simulation server).
/// </summary>
public sealed class TcpRfgpTransport : IRfgpTransport
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;

    public TcpRfgpTransport(string host, int port)
    {
        _client = new TcpClient();
        _client.Connect(host, port);
        _stream = _client.GetStream();
    }

    public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        _stream.ReadTimeout = timeoutMs;
        _stream.WriteTimeout = timeoutMs;
        _stream.Write(txFrame, 0, txFrame.Length);
        _stream.Flush();

        // Synchronize to SOF0/SOF1 then read header + payload + CRC
        var hdr = new byte[7];
        while (true)
        {
            int b0 = _stream.ReadByte();
            if (b0 < 0) throw new TimeoutException("TCP stream closed awaiting RFGP SOF0.");
            if (b0 == RfgpProtocol.Sof0)
            {
                int b1 = _stream.ReadByte();
                if (b1 == RfgpProtocol.Sof1) { hdr[0] = RfgpProtocol.Sof0; hdr[1] = RfgpProtocol.Sof1; break; }
            }
        }
        ReadExact(hdr.AsSpan(2, 5));
        int len = hdr[5] | (hdr[6] << 8);
        var full = new byte[9 + len];
        hdr.CopyTo(full, 0);
        ReadExact(full.AsSpan(7, len + 2));
        return full;
    }

    private void ReadExact(Span<byte> dst)
    {
        int got = 0;
        while (got < dst.Length)
        {
            int n = _stream.Read(dst[got..]);
            if (n <= 0) throw new EndOfStreamException("Unexpected EOF reading RFGP frame.");
            got += n;
        }
    }

    public void Dispose()
    {
        _stream.Dispose();
        _client.Dispose();
    }
}

/// <summary>
/// Full software hardware-behavioral RFGP v1 simulator implementing locks, upper-half write-masks,
/// shadowed dual-write, fault injection, health counters, and schema hash verification for offline GSE/GUI development & tests!
/// </summary>
public sealed class InMemorySimTransport : IRfgpTransport
{
    private readonly RegMapManifest _manifest;
    private readonly Dictionary<ulong, ulong> _regs = [];
    private readonly Dictionary<string, int> _lockSteps = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _lockUntilResetUnlocked = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<ulong, (bool Staged, ulong ShadowVal)> _shadows = [];

    public byte HealthFlags { get; private set; }
    public byte ParityErrors { get; private set; }
    public byte SecdedSbeCount { get; private set; }
    public byte SecdedDbeCount { get; private set; }
    public byte TmrMismatchCount { get; private set; }
    public byte LockErrors { get; private set; }
    public byte ShadowErrors { get; private set; }
    public byte BusErrors { get; private set; }
    public ulong FaultAddr { get; private set; }

    public InMemorySimTransport(RegMapManifest manifest)
    {
        _manifest = manifest;
        Reset();
    }

    public void Reset()
    {
        _regs.Clear();
        _lockSteps.Clear();
        _lockUntilResetUnlocked.Clear();
        _shadows.Clear();
        HealthFlags = ParityErrors = SecdedSbeCount = SecdedDbeCount = TmrMismatchCount = LockErrors = ShadowErrors = BusErrors = 0;
        FaultAddr = 0;

        foreach (var r in _manifest.Registers)
            _regs[r.Offset] = r.ResetValue;
        foreach (var l in _manifest.Locks)
        {
            _lockSteps[l.Name] = 0;
            _lockUntilResetUnlocked[l.Name] = true;
        }
    }

    /// <summary>Simulate an SEU event in the offline hardware simulator for GUI/HSE testing.</summary>
    public void InjectSimulatedSeu(string regName, string kind)
    {
        var r = _manifest.GetRegister(regName);
        FaultAddr = r.Offset;
        switch (kind.ToLowerInvariant())
        {
            case "parity": HealthFlags |= 0x01; if (ParityErrors < 255) ParityErrors++; break;
            case "sbe": HealthFlags |= 0x02; if (SecdedSbeCount < 255) SecdedSbeCount++; break;
            case "dbe": HealthFlags |= 0x04; if (SecdedDbeCount < 255) SecdedDbeCount++; break;
            case "tmr": HealthFlags |= 0x08; if (TmrMismatchCount < 255) TmrMismatchCount++; break;
        }
    }

    public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        RfgpFrame req;
        try
        {
            req = RfgpProtocol.DecodeFrame(txFrame);
        }
        catch (InvalidDataException)
        {
            byte seq = txFrame.Length > 3 ? txFrame[3] : (byte)0;
            var cmd = txFrame.Length > 4 ? (RfgpCommand)txFrame[4] : RfgpCommand.Ping;
            return RfgpProtocol.EncodeFrame(seq, cmd, [(byte)RfgpStatus.ErrCrc], isResponse: true);
        }

        int bw = _manifest.ByteWidth;
        bool be = _manifest.IsBigEndian;

        switch (req.Command)
        {
            case RfgpCommand.Ping:
            {
                var body = new byte[8];
                body[0] = (byte)RfgpStatus.Ok;
                body[1] = RfgpProtocol.ProtoVer;
                body[2] = (byte)bw;
                body[3] = (byte)((be ? 1 : 0) | (_manifest.BitOrder.Equals("msb0", StringComparison.OrdinalIgnoreCase) ? 4 : 0));
                body[4] = (byte)(_manifest.SchemaHash & 0xFF);
                body[5] = (byte)((_manifest.SchemaHash >> 8) & 0xFF);
                body[6] = (byte)((_manifest.SchemaHash >> 16) & 0xFF);
                body[7] = (byte)((_manifest.SchemaHash >> 24) & 0xFF);
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, body, isResponse: true);
            }

            case RfgpCommand.Health:
            {
                byte[] body =
                [
                    (byte)RfgpStatus.Ok,
                    HealthFlags, ParityErrors, SecdedSbeCount, SecdedDbeCount,
                    TmrMismatchCount, LockErrors, ShadowErrors, BusErrors
                ];
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, body, isResponse: true);
            }

            case RfgpCommand.ReadReg:
            {
                if (req.Payload.Length != 4)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadLen], isResponse: true);
                ulong addr = BitConverter.ToUInt32(req.Payload, 0);
                var (ok, val) = BusRead(addr);
                var body = new byte[1 + bw];
                body[0] = (byte)(ok ? RfgpStatus.Ok : RfgpStatus.ErrBusFault);
                RfgpProtocol.PackWord(val, body.AsSpan(1, bw), bw, be);
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, body, isResponse: true);
            }

            case RfgpCommand.WriteReg:
            {
                if (req.Payload.Length != 5 + bw)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadLen], isResponse: true);
                ulong addr = BitConverter.ToUInt32(req.Payload, 0);
                byte wstrb = req.Payload[4];
                ulong data = RfgpProtocol.UnpackWord(req.Payload.AsSpan(5, bw), bw, be);
                bool ok = BusWrite(addr, data, wstrb);
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)(ok ? RfgpStatus.Ok : RfgpStatus.ErrBusFault)], isResponse: true);
            }

            case RfgpCommand.BurstRead:
            {
                if (req.Payload.Length != 6)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadLen], isResponse: true);
                ulong addr = BitConverter.ToUInt32(req.Payload, 0);
                int count = req.Payload[4];
                bool incr = (req.Payload[5] & 1) != 0;
                var body = new byte[1 + count * bw];
                bool allOk = true;
                for (int i = 0; i < count; i++)
                {
                    var (ok, val) = BusRead(addr + (incr ? (ulong)(i * bw) : 0UL));
                    allOk &= ok;
                    RfgpProtocol.PackWord(val, body.AsSpan(1 + i * bw, bw), bw, be);
                }
                body[0] = (byte)(allOk ? RfgpStatus.Ok : RfgpStatus.ErrBusFault);
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, body, isResponse: true);
            }

            case RfgpCommand.BurstWrite:
            {
                if (req.Payload.Length < 6)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadLen], isResponse: true);
                ulong addr = BitConverter.ToUInt32(req.Payload, 0);
                int count = req.Payload[4];
                bool incr = (req.Payload[5] & 1) != 0;
                if (req.Payload.Length != 6 + count * bw)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadLen], isResponse: true);
                bool allOk = true;
                for (int i = 0; i < count; i++)
                {
                    ulong v = RfgpProtocol.UnpackWord(req.Payload.AsSpan(6 + i * bw, bw), bw, be);
                    allOk &= BusWrite(addr + (incr ? (ulong)(i * bw) : 0UL), v, 0xFF);
                }
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)(allOk ? RfgpStatus.Ok : RfgpStatus.ErrBusFault)], isResponse: true);
            }

            case RfgpCommand.RmwReg:
            {
                if (req.Payload.Length != 4 + 2 * bw)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadLen], isResponse: true);
                ulong addr = BitConverter.ToUInt32(req.Payload, 0);
                ulong mask = RfgpProtocol.UnpackWord(req.Payload.AsSpan(4, bw), bw, be);
                ulong val = RfgpProtocol.UnpackWord(req.Payload.AsSpan(4 + bw, bw), bw, be);
                var (rOk, cur) = BusRead(addr);
                if (!rOk)
                    return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBusFault], isResponse: true);
                ulong next = (cur & ~mask) | (val & mask);
                bool wOk = BusWrite(addr, next, 0xFF);
                var body = new byte[1 + bw];
                body[0] = (byte)(wOk ? RfgpStatus.Ok : RfgpStatus.ErrBusFault);
                RfgpProtocol.PackWord(next, body.AsSpan(1, bw), bw, be);
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, body, isResponse: true);
            }

            default:
                return RfgpProtocol.EncodeFrame(req.Seq, req.Command, [(byte)RfgpStatus.ErrBadCmd], isResponse: true);
        }
    }

    private (bool Ok, ulong Value) BusRead(ulong addr)
    {
        var reg = _manifest.Registers.FirstOrDefault(r => r.Offset == addr);
        if (reg is null)
        {
            HealthFlags |= 0x80; if (BusErrors < 255) BusErrors++; FaultAddr = addr;
            return (false, 0);
        }
        if (reg.Name == "RF_HEALTH_FLAGS") return (true, HealthFlags);
        if (reg.Name == "RF_FAULT_ADDR") return (true, FaultAddr);
        if (reg.Name == "RF_ERR_COUNTERS") return (true, (ulong)ParityErrors | ((ulong)SecdedSbeCount << 8) | ((ulong)SecdedDbeCount << 16) | ((ulong)TmrMismatchCount << 24));
        if (reg.Name == "RF_SEC_COUNTERS") return (true, (ulong)LockErrors | ((ulong)ShadowErrors << 8) | ((ulong)BusErrors << 16));
        if (reg.Name == "RF_SCRUB_CTRL") return (true, (_regs.GetValueOrDefault(addr, 1UL) & 1UL) | ((ulong)(SecdedSbeCount + TmrMismatchCount) << 8));
        if (reg.IsLockRegister)
        {
            var lk = _manifest.GetLock(reg.Name);
            if (lk.Mode.Equals("lockuntilreset", StringComparison.OrdinalIgnoreCase))
                return (true, _lockUntilResetUnlocked[lk.Name] ? 1UL : 0UL);
            int step = _lockSteps[lk.Name];
            ulong unlocked = step >= lk.Keys.Count ? 1UL : 0UL;
            return (true, ((ulong)step << 1) | unlocked);
        }

        if (_shadows.TryGetValue(addr, out var sh) && sh.Staged)
            _shadows[addr] = (false, _regs[addr]);

        return (true, _regs.GetValueOrDefault(addr, reg.ResetValue));
    }

    private bool BusWrite(ulong addr, ulong data, byte wstrb)
    {
        var reg = _manifest.Registers.FirstOrDefault(r => r.Offset == addr);
        if (reg is null)
        {
            HealthFlags |= 0x80; if (BusErrors < 255) BusErrors++; FaultAddr = addr;
            return false;
        }
        if (reg.Name is "RF_MAGIC_ID" or "RF_SCHEMA_HASH" or "RF_FAULT_ADDR") return false;
        if (reg.Name == "RF_HEALTH_FLAGS") { HealthFlags &= (byte)~(data & 0xFF); return true; }
        if (reg.Name == "RF_ERR_COUNTERS") { ParityErrors = SecdedSbeCount = SecdedDbeCount = TmrMismatchCount = 0; return true; }
        if (reg.Name == "RF_SEC_COUNTERS") { LockErrors = ShadowErrors = BusErrors = 0; return true; }
        if (reg.Name == "RF_SCRUB_CTRL") { _regs[addr] = data & 1UL; return true; }

        if (reg.IsLockRegister)
        {
            var lk = _manifest.GetLock(reg.Name);
            if (lk.Mode.Equals("lockuntilreset", StringComparison.OrdinalIgnoreCase))
            {
                if (!_lockUntilResetUnlocked[lk.Name]) { HealthFlags |= 0x10; if (LockErrors < 255) LockErrors++; FaultAddr = addr; return false; }
                if ((data & 1UL) == 0) _lockUntilResetUnlocked[lk.Name] = false;
                return true;
            }
            int step = _lockSteps[lk.Name];
            if (step < lk.Keys.Count && lk.Keys[step] == data)
            {
                _lockSteps[lk.Name] = step + 1;
                return true;
            }
            _lockSteps[lk.Name] = 0;
            HealthFlags |= 0x10; if (LockErrors < 255) LockErrors++; FaultAddr = addr;
            return false;
        }

        // Check lock gate
        if (!string.IsNullOrEmpty(reg.Lock))
        {
            var lk = _manifest.GetLock(reg.Lock);
            bool unlocked = lk.Mode.Equals("lockuntilreset", StringComparison.OrdinalIgnoreCase)
                ? _lockUntilResetUnlocked[lk.Name]
                : _lockSteps[lk.Name] >= lk.Keys.Count;
            if (!unlocked)
            {
                HealthFlags |= 0x10; if (LockErrors < 255) LockErrors++; FaultAddr = addr;
                return false;
            }
            if (lk.Mode.Equals("autorelockafterwrite", StringComparison.OrdinalIgnoreCase))
                _lockSteps[lk.Name] = 0;
        }

        // Build effective write mask
        ulong wmask = 0;
        for (int b = 0; b < _manifest.ByteWidth; b++)
            if (((wstrb >> b) & 1) != 0) wmask |= 0xFFUL << (b * 8);

        if (reg.UsesUpperHalfWriteMask)
        {
            int half = reg.Width / 2;
            ulong loM = (1UL << half) - 1UL;
            ulong hiEnable = (data >> half) & loM;
            wmask = (wmask & loM) & hiEnable;
        }

        ulong cur = _regs.GetValueOrDefault(addr, reg.ResetValue);
        ulong next = cur;
        bool anyWritable = false;
        foreach (var f in reg.Fields)
        {
            if (f.Access is "ro" or "roconst" or "rc" or "rs") continue;
            anyWritable = true;
            ulong fm = f.Mask & wmask;
            if (fm == 0) continue;
            next = f.Access switch
            {
                "w1c" => next & ~(data & fm),
                "w1s" => next | (data & fm),
                "w0c" => next & ((data & fm) | ~fm),
                "w0s" => next | (~data & fm),
                "w1t" => next ^ (data & fm),
                "w1p" => next,
                _ => (next & ~fm) | (data & fm)
            };
        }
        if (!anyWritable) return false;

        if (reg.Hardening.Equals("shadow", StringComparison.OrdinalIgnoreCase))
        {
            var st = _shadows.TryGetValue(addr, out var existing) ? existing : (Staged: false, ShadowVal: cur);
            if (!st.Staged)
            {
                _shadows[addr] = (true, next);
                return true;
            }
            if (st.ShadowVal == next)
            {
                _regs[addr] = next;
                _shadows[addr] = (false, next);
                return true;
            }
            _shadows[addr] = (false, cur);
            HealthFlags |= 0x20; if (ShadowErrors < 255) ShadowErrors++; FaultAddr = addr;
            return false;
        }

        _regs[addr] = next;
        return true;
    }

    public void Dispose() { }
}
