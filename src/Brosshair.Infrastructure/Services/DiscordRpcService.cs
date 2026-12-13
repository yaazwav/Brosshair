using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Brosshair.Core.Services;

namespace Brosshair.Infrastructure.Services;

/// <summary>
/// Optional Discord Rich Presence over the local Discord IPC pipe. It never talks to the internet
/// directly and only publishes the active crosshair name plus the overlay state. Every failure is
/// non-fatal: when Discord is closed the app simply waits and retries in the background.
/// </summary>
public sealed class DiscordRpcService : IDisposable
{
    private const int MaxPayloadLength = 1_000_000;
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(20);

    private readonly IAppLogger _logger;
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly object _stateGate = new();
    private readonly long _startedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private bool _enabled;
    private DiscordActivity? _activity;
    private int _revision;

    private Task? _worker;
    private Task? _wakeWaiter;
    private NamedPipeClientStream? _pipe;
    private string _statusText = "Discord Rich Presence kapalı.";
    private bool _connected;
    private bool _disposed;
    private volatile bool _readerClosed;
    private string? _closeReason;

    public DiscordRpcService(IAppLogger logger) => _logger = logger;

    public event EventHandler? StatusChanged;

    public string StatusText => _statusText;
    public bool IsConnected => _connected;

    public void Start()
    {
        if (_worker is not null || _disposed) return;
        _worker = Task.Run(() => RunAsync(_cts.Token));
    }

    /// <summary>Pushes the desired configuration/presence. Safe to call from the UI thread at any time.</summary>
    public void Configure(bool enabled, DiscordActivity? activity)
    {
        if (_disposed) return;
        lock (_stateGate)
        {
            if (_enabled != enabled) _revision++;

            _enabled = enabled;

            if (activity is not null && !Equals(_activity, activity))
            {
                _activity = activity;
                _revision++;
            }
        }

        // Wake the worker so disabling clears the presence immediately instead of on the next poll.
        if (_wake.CurrentCount == 0) _wake.Release();
    }

    private (bool Enabled, DiscordActivity? Activity, int Revision) Snapshot()
    {
        lock (_stateGate)
            return (_enabled, _activity, _revision);
    }

    private async Task WaitAsync(int milliseconds, CancellationToken cancellationToken)
    {
        _wakeWaiter ??= _wake.WaitAsync(cancellationToken);
        var delay = Task.Delay(milliseconds, cancellationToken);
        var completed = await Task.WhenAny(delay, _wakeWaiter).ConfigureAwait(false);
        if (completed == _wakeWaiter) _wakeWaiter = null;
        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var lastRevision = -1;
        var lastSentUtc = DateTimeOffset.MinValue;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var snapshot = Snapshot();

                if (!snapshot.Enabled)
                {
                    if (_pipe is not null) await DisconnectAsync("Discord Rich Presence kapalı.").ConfigureAwait(false);
                    lastRevision = -1;
                    await WaitAsync(1000, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (_pipe is null)
                {
                    var pipe = await TryConnectAsync(DiscordRpcProtocol.DefaultClientId, cancellationToken).ConfigureAwait(false);
                    if (pipe is null)
                    {
                        SetStatus("Discord masaüstü uygulaması bekleniyor…", connected: false);
                        await WaitAsync(5000, cancellationToken).ConfigureAwait(false);
                        continue;
                    }

                    _pipe = pipe;
                    lastRevision = -1;
                    _readerClosed = false;
                    _closeReason = null;
                    SetStatus("Discord'a bağlandı.", connected: true);
                    _logger.Info("Discord Rich Presence connected.");
                }

                if (_readerClosed)
                {
                    _readerClosed = false;
                    var reason = _closeReason;
                    _closeReason = null;
                    await DisconnectAsync(null).ConfigureAwait(false);
                    lastRevision = -1;
                    SetStatus(reason ?? "Discord bağlantıyı kapattı. Yeniden deneniyor…", connected: false);
                    await WaitAsync(3000, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (snapshot.Activity is not null &&
                    (lastRevision != snapshot.Revision || DateTimeOffset.UtcNow - lastSentUtc > HeartbeatInterval))
                {
                    try
                    {
                        var payload = DiscordRpcProtocol.CreateSetActivityPayload(
                            Environment.ProcessId,
                            snapshot.Activity,
                            _startedAtUnix);
                        await WriteFrameAsync(_pipe, DiscordRpcProtocol.OpcodeFrame, payload, cancellationToken).ConfigureAwait(false);
                        lastRevision = snapshot.Revision;
                        lastSentUtc = DateTimeOffset.UtcNow;
                    }
                    catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
                    {
                        if (ex is OperationCanceledException && cancellationToken.IsCancellationRequested) throw;
                        _logger.Warn("Discord presence update failed; reconnecting.", ex);
                        await DisconnectAsync("Discord bağlantısı koptu. Yeniden deneniyor…").ConfigureAwait(false);
                        lastRevision = -1;
                    }
                }

                await WaitAsync(500, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        catch (Exception ex)
        {
            _logger.Error("Discord Rich Presence worker stopped unexpectedly.", ex);
            SetStatus("Discord Rich Presence durdu. Ayarlar değiştiğinde yeniden denenecek.", connected: false);
        }
        finally
        {
            await DisconnectAsync(null).ConfigureAwait(false);
        }
    }

    private async Task<NamedPipeClientStream?> TryConnectAsync(string clientId, CancellationToken cancellationToken)
    {
        for (var index = 0; index < 10; index++)
        {
            if (cancellationToken.IsCancellationRequested) return null;

            var pipe = new NamedPipeClientStream(
                ".",
                $"discord-ipc-{index}",
                PipeDirection.InOut,
                PipeOptions.Asynchronous);

            try
            {
                await pipe.ConnectAsync(150, cancellationToken).ConfigureAwait(false);
                var handshake = DiscordRpcProtocol.CreateHandshakePayload(clientId);
                await WriteFrameAsync(pipe, DiscordRpcProtocol.OpcodeHandshake, handshake, cancellationToken).ConfigureAwait(false);
                _ = Task.Run(() => ReadLoopAsync(pipe, cancellationToken), CancellationToken.None);
                _logger.Info($"Connected to the local Discord IPC pipe (discord-ipc-{index}).");
                return pipe;
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
            {
                pipe.Dispose();
            }
            catch (OperationCanceledException)
            {
                pipe.Dispose();
                return null;
            }
        }

        return null;
    }

    /// <summary>Drains Discord frames so its send buffer never fills, and answers keep-alive pings.</summary>
    private async Task ReadLoopAsync(NamedPipeClientStream pipe, CancellationToken cancellationToken)
    {
        var header = new byte[8];
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (!await ReadExactAsync(pipe, header, cancellationToken).ConfigureAwait(false)) return;
                var opcode = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(0, 4));
                var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4, 4));
                if (length < 0 || length > MaxPayloadLength) return;

                var payload = new byte[length];
                if (!await ReadExactAsync(pipe, payload, cancellationToken).ConfigureAwait(false)) return;

                if (opcode == DiscordRpcProtocol.OpcodePing)
                {
                    var json = Encoding.UTF8.GetString(payload);
                    await WriteFrameAsync(pipe, DiscordRpcProtocol.OpcodePong, json, cancellationToken).ConfigureAwait(false);
                }
                else if (opcode == DiscordRpcProtocol.OpcodeClose)
                {
                    var json = Encoding.UTF8.GetString(payload);
                    _closeReason = DescribeDiscordError(json) ?? "Discord bağlantıyı kapattı. Yeniden deneniyor…";
                    _readerClosed = true;
                    return;
                }
                else if (opcode == DiscordRpcProtocol.OpcodeFrame)
                {
                    var json = Encoding.UTF8.GetString(payload);
                    if (json.Contains("\"evt\":\"ERROR\"", StringComparison.OrdinalIgnoreCase) ||
                        json.Contains("\"evt\": \"ERROR\"", StringComparison.OrdinalIgnoreCase))
                    {
                        _closeReason = DescribeDiscordError(json) ?? "Discord Rich Presence isteğini reddetti.";
                        _readerClosed = true;
                        return;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The writer notices the broken connection and reconnects.
        }
    }

    private static string? DescribeDiscordError(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                return $"Discord: {message.GetString()}";
            if (root.TryGetProperty("data", out var data) &&
                data.ValueKind == JsonValueKind.Object &&
                data.TryGetProperty("message", out var nested) &&
                nested.ValueKind == JsonValueKind.String)
                return $"Discord: {nested.GetString()}";
            if (root.TryGetProperty("code", out var code))
                return $"Discord bağlantıyı kapattı (kod {code}).";
        }
        catch
        {
            // Not JSON we understand; use the generic message.
        }
        return null;
    }

    private static async Task<bool> ReadExactAsync(NamedPipeClientStream pipe, byte[] buffer, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await pipe.ReadAsync(buffer.AsMemory(offset), cancellationToken).ConfigureAwait(false);
            if (read == 0) return false;
            offset += read;
        }
        return true;
    }

    private async Task WriteFrameAsync(NamedPipeClientStream pipe, int opcode, string json, CancellationToken cancellationToken)
    {
        var frame = DiscordRpcProtocol.CreateFrame(opcode, json);
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await pipe.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            await pipe.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    private async Task DisconnectAsync(string? status)
    {
        var pipe = _pipe;
        _pipe = null;
        if (pipe is not null)
        {
            try
            {
                await pipe.DisposeAsync().ConfigureAwait(false);
            }
            catch
            {
                // Best effort.
            }
        }

        if (status is not null) SetStatus(status, connected: false);
    }

    private void SetStatus(string text, bool connected)
    {
        if (string.Equals(_statusText, text, StringComparison.Ordinal) && _connected == connected) return;
        _statusText = text;
        _connected = connected;
        _logger.Debug($"Discord Rich Presence status: {text}");
        try
        {
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
        catch
        {
            // Status subscribers must not be able to kill the worker.
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts.Cancel();
        try
        {
            _worker?.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
            // Shutdown is best effort.
        }

        try
        {
            _pipe?.Dispose();
            _pipe = null;
        }
        catch
        {
            // Ignore.
        }

        _writeGate.Dispose();
        _wake.Dispose();
        _cts.Dispose();
    }
}
