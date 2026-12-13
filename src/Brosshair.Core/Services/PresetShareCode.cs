using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Brosshair.Core.Models;

namespace Brosshair.Core.Services;

/// <summary>
/// Compact, copy/paste friendly preset exchange format. The selected preset is JSON serialized,
/// gzip compressed and wrapped in a URL-safe base64 payload with a truncated SHA-256 checksum so
/// broken or edited codes are rejected before any data reaches the repository.
/// </summary>
public static class PresetShareCode
{
    public const string Prefix = "BRX1";
    public const int MaxCompressedBytes = 64 * 1024;
    public const int MaxDecompressedBytes = 256 * 1024;

    private const int ChecksumLength = 8;

    public static string Create(Preset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        var copy = preset.Clone();
        copy.Validate();

        var json = PresetSerializer.SerializePreset(copy);
        var payload = Compress(Encoding.UTF8.GetBytes(json));
        var checksum = Checksum(payload);
        return $"{Prefix}.{ToBase64Url(payload)}.{ToBase64Url(checksum)}";
    }

    public static Preset Parse(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new PresetImportException("Paylaşım kodu boş.");

        var normalized = RemoveWhitespace(code);
        var parts = normalized.Split('.');
        if (parts.Length != 3 || !string.Equals(parts[0], Prefix, StringComparison.OrdinalIgnoreCase))
            throw new PresetImportException("Bu metin bir Brosshair paylaşım kodu değil.");

        byte[] payload;
        byte[] expectedChecksum;
        try
        {
            payload = FromBase64Url(parts[1]);
            expectedChecksum = FromBase64Url(parts[2]);
        }
        catch (FormatException ex)
        {
            throw new PresetImportException("Paylaşım kodu bozuk veya eksik. Kodu eksiksiz kopyaladığından emin ol.", ex);
        }

        if (payload.Length == 0 || payload.Length > MaxCompressedBytes)
            throw new PresetImportException("Paylaşım kodu beklenmeyen boyutta.");
        if (expectedChecksum.Length != ChecksumLength)
            throw new PresetImportException("Paylaşım kodu doğrulanamadı.");

        var actualChecksum = Checksum(payload);
        if (!CryptographicOperations.FixedTimeEquals(expectedChecksum, actualChecksum))
            throw new PresetImportException("Paylaşım kodu doğrulanamadı. Kod eksik veya değiştirilmiş olabilir.");

        byte[] jsonBytes;
        try
        {
            jsonBytes = Decompress(payload);
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException)
        {
            throw new PresetImportException("Paylaşım kodu içeriği okunamadı.", ex);
        }

        var json = Encoding.UTF8.GetString(jsonBytes);
        return PresetSerializer.DeserializePreset(json);
    }

    public static bool TryParse(string? code, out Preset? preset, out string? error)
    {
        try
        {
            preset = Parse(code ?? string.Empty);
            error = null;
            return true;
        }
        catch (PresetImportException ex)
        {
            preset = null;
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Cheap check used by the UI before showing a full validation error.</summary>
    public static bool LooksLikeShareCode(string? code) =>
        !string.IsNullOrWhiteSpace(code) &&
        RemoveWhitespace(code).StartsWith(Prefix + ".", StringComparison.OrdinalIgnoreCase);

    private static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
            gzip.Write(data, 0, data.Length);
        return output.ToArray();
    }

    private static byte[] Decompress(byte[] payload)
    {
        using var input = new MemoryStream(payload, writable: false);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();

        var buffer = new byte[8192];
        while (true)
        {
            var read = gzip.Read(buffer, 0, buffer.Length);
            if (read <= 0) break;
            if (output.Length + read > MaxDecompressedBytes)
                throw new PresetImportException("Paylaşım kodu izin verilen boyuttan büyük.");
            output.Write(buffer, 0, read);
        }

        return output.ToArray();
    }

    private static byte[] Checksum(byte[] payload) =>
        SHA256.HashData(payload)[..ChecksumLength];

    private static string RemoveWhitespace(string value)
    {
        if (!value.Any(char.IsWhiteSpace)) return value;
        return string.Concat(value.Where(character => !char.IsWhiteSpace(character)));
    }

    private static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        var padding = base64.Length % 4;
        if (padding > 0) base64 += new string('=', 4 - padding);
        return Convert.FromBase64String(base64);
    }
}
