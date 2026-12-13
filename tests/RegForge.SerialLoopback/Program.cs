using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using RegForge.Hse;

// A private pseudo-terminal exercises System.IO.Ports without relying on user devices.
if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("Run on Linux.");
var name = new byte[256];
if (OpenPty(out int master, out int slave, name, 0, 0) != 0)
    throw new IOException($"openpty failed with errno {Marshal.GetLastPInvokeError()}.");
using var peer = new FileStream(new SafeFileHandle(master, true), FileAccess.ReadWrite, 1);
using var terminal = new SafeFileHandle(slave, true);
string path = System.Text.Encoding.UTF8.GetString(name, 0, Array.IndexOf(name, (byte)0));
terminal.Dispose();
byte[] request = RfgpProtocol.EncodeFrame(42, RfgpCommand.Ping, []);
byte[] response = RfgpProtocol.EncodeFrame(42, RfgpCommand.Ping, [0, 1, 4, 0, 4, 3, 2, 1], true);
using (var port = new SerialRfgpTransport(path))
{
    var server = Task.Run(() =>
    {
        byte[] received = new byte[request.Length];
        peer.ReadExactly(received);
        if (!received.SequenceEqual(request)) throw new InvalidDataException("Unexpected request.");
        peer.Write([0x55, 0xA5]);
        foreach (byte b in response) peer.WriteByte(b);
    });
    if (!port.ExchangeFrame(request).SequenceEqual(response)) throw new InvalidDataException("Unexpected reply.");
    await server.WaitAsync(TimeSpan.FromSeconds(2));
    try { port.ExchangeFrame(request, 75); throw new IOException("Missing timeout."); }
    catch (TimeoutException) { }
}
using var reopened = new SerialRfgpTransport(path, 9600);
reopened.Dispose();
try { reopened.ExchangeFrame(request); throw new IOException("Disposed port accepted a request."); }
catch (ObjectDisposedException) { }
Console.WriteLine("Serial PTY passed. Request, noisy reply, timeout, reopen at 9600 and disposal verified.");

[DllImport("libutil.so.1", EntryPoint = "openpty", SetLastError = true)]
static extern int OpenPty(out int master, out int slave, [Out] byte[] name, nint termios, nint size);
