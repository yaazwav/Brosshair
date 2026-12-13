using System.Buffers.Binary;
using System.Text.Json;
using Brosshair.Core.Models;

namespace Brosshair.Core.Services;

/// <summary>
/// Presence shown to Discord. Kept deliberately small so nothing sensitive ever leaves the PC.
/// The optional large image references a Rich Presence asset uploaded to the Discord application.
/// </summary>
public sealed record DiscordActivity(
    string Details,
    string State,
    string? LargeImageKey = null,
    string? LargeImageText = null);

/// <summary>
/// Minimal, dependency-free implementation of the Discord IPC wire protocol. Discord Rich Presence
/// uses a local named pipe and length-prefixed JSON frames; no HTTP request or bot token is involved.
/// </summary>
public static class DiscordRpcProtocol
{
    public const int OpcodeHandshake = 0;
    public const int OpcodeFrame = 1;
    public const int OpcodeClose = 2;
    public const int OpcodePing = 3;
    public const int OpcodePong = 4;

    public const int MaxDetailsLength = 128;
    public const int MaxStateLength = 128;
    public const int MaxAssetKeyLength = 256;
    public const int MaxAssetTextLength = 128;
    private const int MaxPayloadLength = 1_000_000;

    /// <summary>Name shown by Discord for the application. Must match the application name in the portal.</summary>
    public const string ApplicationName = "Brosshair";

    /// <summary>Key of the Rich Presence asset uploaded under the application's Art Assets.</summary>
    public const string LargeImageAssetKey = "brosshair";

    /// <summary>Application ID shipped with Brosshair. Every install uses this single ID.</summary>
    public const string DefaultClientId = "1581622737804206102";

    /// <summary>Discord Application IDs are numeric snowflakes. Rejecting garbage avoids pointless retries.</summary>
    public static bool IsValidClientId(string? clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId)) return false;
        var trimmed = clientId.Trim();
        if (trimmed.Length is < 15 or > 22) return false;
        foreach (var c in trimmed)
            if (c is < '0' or > '9') return false;
        return true;
    }

    public static string CreateHandshakePayload(string clientId)
    {
        if (!IsValidClientId(clientId)) throw new ArgumentException("A valid Discord Application ID is required.", nameof(clientId));
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["v"] = 1,
            ["client_id"] = clientId.Trim()
        });
    }

    public static string CreateSetActivityPayload(int processId, DiscordActivity activity, long? startedAtUnixSeconds = null)
    {
        var details = Sanitize(activity.Details, MaxDetailsLength);
        var state = Sanitize(activity.State, MaxStateLength);

        var activityPayload = new Dictionary<string, object?>
        {
            ["details"] = details,
            ["state"] = state,
            ["instance"] = true
        };
        if (startedAtUnixSeconds is > 0)
            activityPayload["timestamps"] = new Dictionary<string, object?> { ["start"] = startedAtUnixSeconds.Value };

        var assets = new Dictionary<string, object?>();
        var imageKey = Sanitize(activity.LargeImageKey, MaxAssetKeyLength);
        if (imageKey.Length > 0) assets["large_image"] = imageKey;
        var imageText = Sanitize(activity.LargeImageText, MaxAssetTextLength);
        if (imageText.Length > 0) assets["large_text"] = imageText;
        if (assets.Count > 0) activityPayload["assets"] = assets;

        var payload = new Dictionary<string, object?>
        {
            ["cmd"] = "SET_ACTIVITY",
            ["args"] = new Dictionary<string, object?>
            {
                ["pid"] = processId,
                ["activity"] = activityPayload
            },
            ["nonce"] = Guid.NewGuid().ToString("N")
        };
        return JsonSerializer.Serialize(payload);
    }

    /// <summary>Builds the presence shown for the current crosshair without exposing game or system data.</summary>
    public static DiscordActivity BuildActivity(AppSettings settings, bool overlayVisible)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var name = string.IsNullOrWhiteSpace(settings.ActivePresetName) ? "Özel nişangah" : settings.ActivePresetName.Trim();
        var state = !settings.OverlayEnabled
            ? "Katman kapalı"
            : overlayVisible ? "Katman etkin" : "Katman gizli";
        return new DiscordActivity($"Nişangah: {name}", state, LargeImageAssetKey, ApplicationName);
    }

    /// <summary>Encodes one IPC frame: 4-byte little-endian opcode, 4-byte length, UTF-8 JSON payload.</summary>
    public static byte[] CreateFrame(int opcode, string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var payload = System.Text.Encoding.UTF8.GetBytes(json);
        if (payload.Length > MaxPayloadLength)
            throw new ArgumentException("Discord IPC yükü çok büyük.", nameof(json));

        var frame = new byte[8 + payload.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0, 4), opcode);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(4, 4), payload.Length);
        payload.CopyTo(frame.AsSpan(8));
        return frame;
    }

    /// <summary>Decodes a complete frame. Returns false when the buffer does not contain one whole frame.</summary>
    public static bool TryParseFrame(ReadOnlySpan<byte> buffer, out int opcode, out string json, out int consumed)
    {
        opcode = 0;
        json = string.Empty;
        consumed = 0;
        if (buffer.Length < 8) return false;

        opcode = BinaryPrimitives.ReadInt32LittleEndian(buffer[..4]);
        var length = BinaryPrimitives.ReadInt32LittleEndian(buffer.Slice(4, 4));
        if (length < 0 || length > MaxPayloadLength || buffer.Length < 8 + length) return false;

        json = System.Text.Encoding.UTF8.GetString(buffer.Slice(8, length));
        consumed = 8 + length;
        return true;
    }

    /// <summary>Discord rejects newlines and control characters in presence text.</summary>
    public static string Sanitize(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var cleaned = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (cleaned.Length <= maxLength) return cleaned;
        return cleaned.Length <= 3 ? cleaned[..maxLength] : cleaned[..(maxLength - 1)] + "…";
    }
}
