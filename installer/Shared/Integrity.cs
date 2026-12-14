using System;
using System.IO;
using System.Security.Cryptography;

namespace Brosshair.Installer;

/// <summary>Raised when an embedded artifact does not match its expected SHA-256.</summary>
public sealed class IntegrityException : Exception
{
    public IntegrityException(string message) : base(message) { }
}

/// <summary>
/// Expected hashes for the embedded artifacts. The setup executable fills these from build generated
/// constants; the uninstaller leaves them empty because it does not extract a payload.
/// </summary>
public static class IntegrityExpectations
{
    public static string PayloadZip { get; set; } = string.Empty;
    public static string UninstallerExe { get; set; } = string.Empty;
    public static string AppExe { get; set; } = string.Empty;
}

/// <summary>SHA-256 helpers that work on both .NET Framework 4.8 and modern .NET.</summary>
public static class Integrity
{
    public static string ComputeSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return ComputeSha256(stream);
    }

    public static string ComputeSha256(Stream stream)
    {
        using var sha = SHA256.Create();
        return ToHex(sha.ComputeHash(stream));
    }

    public static void VerifyFile(string path, string expectedHex, string label)
    {
        using var stream = File.OpenRead(path);
        VerifyStream(stream, expectedHex, label);
    }

    /// <summary>
    /// Verifies the stream and rewinds it so the caller can still read the content afterwards.
    /// </summary>
    public static void VerifyStream(Stream stream, string expectedHex, string label)
    {
        var expected = Normalize(expectedHex);
        if (expected.Length != 64)
            throw new IntegrityException($"{label} için beklenen SHA-256 değeri tanımlı değil. Kurulum güvenli biçimde sürdürülemez.");

        var actual = ComputeSha256(stream);
        if (stream.CanSeek) stream.Position = 0;

        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            throw new IntegrityException(
                $"{label} bütünlük doğrulaması başarısız oldu. Dosya değiştirilmiş olabilir.\nBeklenen: {expected}\nBulunan: {actual}");
    }

    public static string Normalize(string? hex) =>
        (hex ?? string.Empty).Trim().Replace(" ", string.Empty).Replace("-", string.Empty).ToLowerInvariant();

    private static string ToHex(byte[] bytes)
    {
        const string alphabet = "0123456789abcdef";
        var chars = new char[bytes.Length * 2];
        for (var index = 0; index < bytes.Length; index++)
        {
            chars[index * 2] = alphabet[bytes[index] >> 4];
            chars[index * 2 + 1] = alphabet[bytes[index] & 0xF];
        }
        return new string(chars);
    }
}
