using System.IO;
using System.Text;

namespace Brosshair.Installer.Tests;

public sealed class IntegrityTests
{
    [Fact]
    public void ComputesKnownSha256()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("abc"));
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Integrity.ComputeSha256(stream));
    }

    [Fact]
    public void VerifyStreamRewindsAfterSuccess()
    {
        var bytes = Encoding.UTF8.GetBytes("payload");
        using var stream = new MemoryStream(bytes);
        var hash = Integrity.ComputeSha256(stream);
        stream.Position = 0;

        Integrity.VerifyStream(stream, hash, "test");

        Assert.Equal(0, stream.Position);
        var buffer = new byte[bytes.Length];
        Assert.Equal(bytes.Length, stream.Read(buffer, 0, buffer.Length));
    }

    [Fact]
    public void VerifyStreamThrowsAndRewindsOnMismatch()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("abc"));

        Assert.Throws<IntegrityException>(() => Integrity.VerifyStream(stream, new string('0', 64), "test"));

        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("abc123")]
    public void VerifyStreamFailsClosedWithoutAValidHash(string expected)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("abc"));
        Assert.Throws<IntegrityException>(() => Integrity.VerifyStream(stream, expected, "test"));
    }

    [Fact]
    public void NormalizeAcceptsUppercaseSpacesAndDashes()
    {
        Assert.Equal("abcdef", Integrity.Normalize(" AB-CD-EF "));
    }

    [Fact]
    public void VerifyFileMatchesComputedHash()
    {
        using var temp = new TempDirectory();
        var path = temp.File("payload.bin", "hello world");
        var hash = Integrity.ComputeSha256(path);

        Integrity.VerifyFile(path, hash, "payload");

        Assert.Throws<IntegrityException>(() => Integrity.VerifyFile(path, new string('a', 64), "payload"));
    }
}
