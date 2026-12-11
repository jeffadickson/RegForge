using System.Diagnostics;

namespace RegForge.Hse;

/// <summary>
/// Base Decorator for <see cref="IRfgpTransport"/> enabling clean, composable middleware stacks
/// (Retry -> Metrics -> Logging -> FaultInjection -> Serial/TCP/Sim) without modifying generated or client code.
/// </summary>
public abstract class RfgpTransportDecorator(IRfgpTransport inner) : IRfgpTransport
{
    protected IRfgpTransport Inner { get; } = inner;

    public abstract byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000);

    public virtual void Dispose() => Inner.Dispose();
}

/// <summary>
/// Decorator that automatically retries RFGP exchanges on transient CRC errors (<see cref="RfgpStatus.ErrCrc"/>)
/// or <see cref="TimeoutException"/> / <see cref="InvalidDataException"/>.
/// </summary>
public sealed class RetryTransport(IRfgpTransport inner, int maxRetries = 3) : RfgpTransportDecorator(inner)
{
    public int RetryCount { get; private set; }

    public override byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        Exception? lastEx = null;
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                byte[] rx = Inner.ExchangeFrame(txFrame, timeoutMs);
                var decoded = RfgpProtocol.DecodeFrame(rx);
                if (decoded.Payload.Length > 0 && (RfgpStatus)decoded.Payload[0] == RfgpStatus.ErrCrc && attempt < maxRetries)
                {
                    RetryCount++;
                    continue;
                }
                return rx;
            }
            catch (Exception ex) when (ex is TimeoutException or InvalidDataException && attempt < maxRetries)
            {
                lastEx = ex;
                RetryCount++;
            }
        }
        throw lastEx ?? new TimeoutException("RFGP exchange exceeded max retries.");
    }
}

/// <summary>
/// Decorator collecting live frame counts, byte totals, and round-trip latency telemetry.
/// </summary>
public sealed class MetricsTransport(IRfgpTransport inner) : RfgpTransportDecorator(inner)
{
    public long FrameCount { get; private set; }
    public long TxBytes { get; private set; }
    public long RxBytes { get; private set; }
    public double TotalLatencyMs { get; private set; }
    public double AvgLatencyMs => FrameCount == 0 ? 0.0 : TotalLatencyMs / FrameCount;

    public override byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        long t0 = Stopwatch.GetTimestamp();
        byte[] rx = Inner.ExchangeFrame(txFrame, timeoutMs);
        TotalLatencyMs += Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        FrameCount++;
        TxBytes += txFrame.Length;
        RxBytes += rx.Length;
        return rx;
    }
}

/// <summary>
/// Decorator invoking a structured logging callback on every TX/RX frame (ideal for LogForge / GUI monitors).
/// </summary>
public sealed class LoggingTransport(IRfgpTransport inner, Action<byte[], byte[], double> onFrame) : RfgpTransportDecorator(inner)
{
    public override byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        long t0 = Stopwatch.GetTimestamp();
        byte[] rx = Inner.ExchangeFrame(txFrame, timeoutMs);
        onFrame(txFrame, rx, Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
        return rx;
    }
}

/// <summary>
/// Deterministic fault-injection Decorator that corrupts the CRC on the first N frames
/// to verify <see cref="RetryTransport"/> resilience in unit tests &amp; HIL demos!
/// </summary>
public sealed class FaultInjectTransport(IRfgpTransport inner, int corruptFirstNFrames = 1) : RfgpTransportDecorator(inner)
{
    private int _remaining = corruptFirstNFrames;
    public int InjectedFaults { get; private set; }

    public override byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        if (_remaining > 0)
        {
            _remaining--;
            InjectedFaults++;
            byte[] bad = (byte[])txFrame.Clone();
            bad[^1] ^= 0xFF;
            return Inner.ExchangeFrame(bad, timeoutMs);
        }
        return Inner.ExchangeFrame(txFrame, timeoutMs);
    }
}
