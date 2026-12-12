using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace RegForge.Core.Diagnostics;

/// <summary>
/// Log severity levels aligned with the LogForge canonical wire schema.
/// </summary>
public enum LogForgeLevel
{
    Trace = 0,
    Debug = 1,
    Info  = 2,
    Warn  = 3,
    Error = 4,
    Fatal = 5,
    Off   = 99
}

/// <summary>
/// Zero-overhead structured debug logger compatible with the LogForge NDJSON / OTLP wire protocol.
/// </summary>
/// <remarks>
/// Implements LogForge's Tier-2 lock-free atomic gate (<see cref="Volatile.Read(ref int)"/>) combined with
/// a C# <see cref="InterpolatedStringHandlerAttribute"/> so calls with logging off allocate 0 formatting bytes
/// and never evaluate interpolated arguments. When enabled via CLI (<c>--debug</c>, <c>--trace</c>,
/// <c>--log-file</c>, or <c>--logforge-url</c>), emits structured LogForge NDJSON records and/or pretty console output.
/// </remarks>
public static class RegForgeLog
{
    private static int _minLevel = (int)LogForgeLevel.Off;
    private static bool _consolePretty;
    private static StreamWriter? _ndjsonWriter;
    private static string? _httpUrl;
    private static string? _runId;
    private static readonly Lock _sync = new();
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromMilliseconds(500) };

    /// <summary>Fast lock-free check used by interpolated string handlers and hot paths.</summary>
    public static bool IsEnabled(LogForgeLevel level) => (int)level >= Volatile.Read(ref _minLevel);

    /// <summary>Configure sinks and minimum severity for LogForge structured telemetry.</summary>
    public static void Configure(
        LogForgeLevel minLevel,
        bool consolePretty = false,
        string? ndjsonFilePath = null,
        string? logForgeHttpUrl = null)
    {
        lock (_sync)
        {
            _ndjsonWriter?.Dispose();
            _ndjsonWriter = null;
            _runId = Guid.NewGuid().ToString("N");
            _consolePretty = consolePretty;
            _httpUrl = string.IsNullOrWhiteSpace(logForgeHttpUrl) ? null : logForgeHttpUrl;

            if (!string.IsNullOrWhiteSpace(ndjsonFilePath))
            {
                string full = Path.GetFullPath(ndjsonFilePath);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                _ndjsonWriter = new StreamWriter(full, append: true, new UTF8Encoding(false)) { AutoFlush = true };
            }

            bool hasSink = _consolePretty || _ndjsonWriter is not null || _httpUrl is not null;
            Volatile.Write(ref _minLevel, hasSink ? (int)minLevel : (int)LogForgeLevel.Off);
        }
    }

    /// <summary>Disable all logging and release file handles.</summary>
    public static void Shutdown()
    {
        lock (_sync)
        {
            Volatile.Write(ref _minLevel, (int)LogForgeLevel.Off);
            _consolePretty = false;
            _httpUrl = null;
            _runId = null;
            _ndjsonWriter?.Dispose();
            _ndjsonWriter = null;
        }
    }

    public static void Trace(string stage, [InterpolatedStringHandlerArgument] ref LogForgeStringHandler msg, params ReadOnlySpan<(string Key, object? Value)> fields)
    {
        if (IsEnabled(LogForgeLevel.Trace)) Emit(LogForgeLevel.Trace, stage, msg.ToStringAndClear(), fields);
    }

    public static void Debug(string stage, [InterpolatedStringHandlerArgument] ref LogForgeStringHandler msg, params ReadOnlySpan<(string Key, object? Value)> fields)
    {
        if (IsEnabled(LogForgeLevel.Debug)) Emit(LogForgeLevel.Debug, stage, msg.ToStringAndClear(), fields);
    }

    public static void Info(string stage, [InterpolatedStringHandlerArgument] ref LogForgeStringHandler msg, params ReadOnlySpan<(string Key, object? Value)> fields)
    {
        if (IsEnabled(LogForgeLevel.Info)) Emit(LogForgeLevel.Info, stage, msg.ToStringAndClear(), fields);
    }

    public static void Warn(string stage, [InterpolatedStringHandlerArgument] ref LogForgeStringHandler msg, params ReadOnlySpan<(string Key, object? Value)> fields)
    {
        if (IsEnabled(LogForgeLevel.Warn)) Emit(LogForgeLevel.Warn, stage, msg.ToStringAndClear(), fields);
    }

    public static void Error(string stage, [InterpolatedStringHandlerArgument] ref LogForgeStringHandler msg, params ReadOnlySpan<(string Key, object? Value)> fields)
    {
        if (IsEnabled(LogForgeLevel.Error)) Emit(LogForgeLevel.Error, stage, msg.ToStringAndClear(), fields);
    }

    /// <summary>Zero-allocation RAII stage timer that records elapsed milliseconds on disposal.</summary>
    public static StageScope Stage(string stageName) => new(stageName);

    public readonly struct StageScope : IDisposable
    {
        private readonly string _stage;
        private readonly long _startTs;
        private readonly bool _active;

        public StageScope(string stage)
        {
            _stage = stage;
            _active = IsEnabled(LogForgeLevel.Debug);
            _startTs = _active ? Stopwatch.GetTimestamp() : 0;
            if (_active)
                Emit(LogForgeLevel.Debug, stage, $"Entering stage '{stage}'", []);
        }

        public void Dispose()
        {
            if (!_active) return;
            double ms = Stopwatch.GetElapsedTime(_startTs).TotalMilliseconds;
            Emit(LogForgeLevel.Debug, _stage, $"Completed stage '{_stage}' in {ms:0.00} ms", [("elapsedMs", Math.Round(ms, 3))]);
        }
    }

    internal static void Emit(LogForgeLevel level, string stage, string message, ReadOnlySpan<(string Key, object? Value)> fields)
    {
        string ts = DateTimeOffset.UtcNow.ToString("O");
        string lvl = level.ToString().ToUpperInvariant();

        string? ndjson = null;
        if (_ndjsonWriter is not null || _httpUrl is not null)
        {
            var dict = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["timestamp"] = ts,
                ["application"] = "RegForge",
                ["runId"] = _runId,
                ["level"] = lvl,
                ["logger"] = "RegForge",
                ["stage"] = stage,
                ["message"] = message
            };
            if (!fields.IsEmpty)
            {
                var fMap = new Dictionary<string, object?>(fields.Length);
                foreach (var (k, v) in fields) fMap[k] = v;
                dict["fields"] = fMap;
                // LogForge indexes elapsedMs at the event root for its waterfall.
                if (fMap.TryGetValue("elapsedMs", out var duration)) dict["elapsedMs"] = duration;
            }
            ndjson = JsonSerializer.Serialize(dict);
        }

        lock (_sync)
        {
            if (_consolePretty)
            {
                var sb = new StringBuilder();
                sb.Append($"[{ts[11..23]}] [{lvl,-5}] [{stage}] {message}");
                foreach (var (k, v) in fields) sb.Append($" {k}={v}");
                Console.Error.WriteLine(sb.ToString());
            }
            if (_ndjsonWriter is not null && ndjson is not null)
                _ndjsonWriter.WriteLine(ndjson);
            if (_httpUrl is not null && ndjson is not null)
            {
                try
                {
                    using var content = new StringContent(ndjson, Encoding.UTF8, "application/x-ndjson");
                    using var response = _http.PostAsync(_httpUrl, content).GetAwaiter().GetResult();
                }
                catch
                {
                    // Never crash compilation because a live LogForge viewer is offline
                }
            }
        }
    }
}

/// <summary>
/// C# interpolated string handler that short-circuits formatting with 0 heap allocations when logging is disabled.
/// </summary>
[InterpolatedStringHandler]
public ref struct LogForgeStringHandler
{
    private StringBuilder? _sb;

    public LogForgeStringHandler(int literalLength, int formattedCount, out bool isEnabled)
    {
        // This shared handler doesn't receive the caller's severity. Only Off can
        // suppress construction globally. Each entry point filters its own event.
        isEnabled = RegForgeLog.IsEnabled(LogForgeLevel.Fatal);
        _sb = isEnabled ? new StringBuilder(literalLength + formattedCount * 8) : null;
    }

    public void AppendLiteral(string s) => _sb?.Append(s);
    public void AppendFormatted<T>(T value) => _sb?.Append(value);
    public void AppendFormatted<T>(T value, string? format) => _sb?.Append(value is IFormattable f ? f.ToString(format, null) : value?.ToString());
    public string ToStringAndClear() => _sb?.ToString() ?? string.Empty;
}
