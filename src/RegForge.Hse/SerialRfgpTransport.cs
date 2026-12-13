using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Ports;

namespace RegForge.Hse;

/// <summary>Owns an RFGP serial link with eight data bits, no parity, one stop bit and no flow control.</summary>
public sealed class SerialRfgpTransport : IRfgpTransport
{
    private readonly SerialPort _port;
    private readonly Lock _gate = new();

    /// <summary>Open a local port such as COM5 or /dev/ttyUSB0. The default is 115200 baud.</summary>
    public SerialRfgpTransport(string portName, int baudRate = 115200)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(portName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(baudRate);
        _port = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One);
        try { _port.Open(); }
        catch { _port.Dispose(); throw; }
    }

    /// <summary>Send once and receive one frame with a shared, positive millisecond timeout.</summary>
    public byte[] ExchangeFrame(byte[] txFrame, int timeoutMs = 1000)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(!_port.IsOpen, this);
            return RfgpWire.Exchange(txFrame, timeoutMs, _port.Write, _port.Read,
                ms => _port.WriteTimeout = ms, ms => _port.ReadTimeout = ms);
        }
    }

    /// <summary>Close the port after any active exchange completes.</summary>
    public void Dispose()
    {
        lock (_gate) _port.Dispose();
    }
}

/// <summary>Shared stream framing. CRC, command and sequence validation belong to the client.</summary>
internal static class RfgpWire
{
    internal static byte[] Exchange(byte[] request, int timeoutMs, Action<byte[], int, int> write,
        Func<byte[], int, int, int> read, Action<int> setWriteTimeout, Action<int> setReadTimeout)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutMs);
        long start = Stopwatch.GetTimestamp();
        setWriteTimeout(timeoutMs);
        write(request, 0, request.Length);

        // A partial read or a noisy line must never restart the exchange budget.
        int previous = 0;
        void Fill(byte[] buffer, int offset, int end)
        {
            while (offset < end)
            {
                long remaining = timeoutMs - Stopwatch.GetElapsedTime(start).Ticks / TimeSpan.TicksPerMillisecond;
                if (remaining <= 0) throw new TimeoutException("RFGP reply timed out.");
                if (remaining != previous) setReadTimeout(previous = (int)remaining);
                int n = read(buffer, offset, end - offset);
                if (n == 0) throw new EndOfStreamException("Incomplete RFGP reply.");
                offset += n;
            }
        }

        var header = new byte[7];
        do
        {
            Fill(header, 1, 2);
            if (header[0] == RfgpProtocol.Sof0 && header[1] == RfgpProtocol.Sof1) break;
            // Retain the newest byte so A5 A5 5A synchronizes on the second A5.
            header[0] = header[1];
        } while (true);

        Fill(header, 2, header.Length);
        int length = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(5));
        var frame = new byte[header.Length + length + 2];
        header.CopyTo(frame, 0);
        Fill(frame, header.Length, frame.Length);
        return frame;
    }
}
