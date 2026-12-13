using System.Buffers.Binary;
using System.Text.Json;
using Brosshair.Core.Models;
using Brosshair.Core.Services;

namespace Brosshair.Core.Tests;

public class DiscordRpcProtocolTests
{
    [Theory]
    [InlineData("345229890980937739")]
    [InlineData("123456789012345")]
    [InlineData("1234567890123456789012")]
    [InlineData(" 345229890980937739 ")]
    public void ValidClientIdsAreAccepted(string clientId)
    {
        Assert.True(DiscordRpcProtocol.IsValidClientId(clientId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234")]
    [InlineData("12345678901234567890123")]
    [InlineData("12345678901234567a")]
    [InlineData("-1234567890123456")]
    public void InvalidClientIdsAreRejected(string? clientId)
    {
        Assert.False(DiscordRpcProtocol.IsValidClientId(clientId));
    }

    [Fact]
    public void HandshakePayloadContainsVersionAndTrimmedClientId()
    {
        var json = DiscordRpcProtocol.CreateHandshakePayload(" 345229890980937739 ");
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal(1, root.GetProperty("v").GetInt32());
        Assert.Equal("345229890980937739", root.GetProperty("client_id").GetString());
    }

    [Fact]
    public void HandshakeRejectsInvalidClientId()
    {
        Assert.Throws<ArgumentException>(() => DiscordRpcProtocol.CreateHandshakePayload("invalid"));
    }

    [Fact]
    public void DefaultClientIdIsValid()
    {
        Assert.True(DiscordRpcProtocol.IsValidClientId(DiscordRpcProtocol.DefaultClientId));
        Assert.Equal("1581622737804206102", DiscordRpcProtocol.DefaultClientId);
    }

    [Fact]
    public void BuildActivityUsesPresetNameAndOverlayState()
    {
        var settings = new AppSettings
        {
            OverlayEnabled = true,
            ActivePresetName = "  Classic White  "
        };

        Assert.Equal(new DiscordActivity("Nişangah: Classic White", "Katman etkin", "brosshair", "Brosshair"),
            DiscordRpcProtocol.BuildActivity(settings, overlayVisible: true));
        Assert.Equal(new DiscordActivity("Nişangah: Classic White", "Katman gizli", "brosshair", "Brosshair"),
            DiscordRpcProtocol.BuildActivity(settings, overlayVisible: false));

        settings.OverlayEnabled = false;
        Assert.Equal(new DiscordActivity("Nişangah: Classic White", "Katman kapalı", "brosshair", "Brosshair"),
            DiscordRpcProtocol.BuildActivity(settings, overlayVisible: true));
    }

    [Fact]
    public void BuildActivityFallsBackToCustomCrosshair()
    {
        var settings = new AppSettings { ActivePresetName = "   " };
        Assert.Equal("Nişangah: Özel nişangah", DiscordRpcProtocol.BuildActivity(settings, true).Details);
    }

    [Fact]
    public void BuildActivityRejectsNullSettings()
    {
        Assert.Throws<ArgumentNullException>(() => DiscordRpcProtocol.BuildActivity(null!, true));
    }

    [Theory]
    [InlineData("  hello \n world  ", 128, "hello world")]
    [InlineData("a\tb\r\nc", 128, "a b c")]
    [InlineData(null, 128, "")]
    [InlineData("   ", 128, "")]
    public void SanitizeCollapsesWhitespace(string? text, int maxLength, string expected)
    {
        Assert.Equal(expected, DiscordRpcProtocol.Sanitize(text, maxLength));
    }

    [Fact]
    public void SanitizeTruncatesWithEllipsis()
    {
        var result = DiscordRpcProtocol.Sanitize(new string('a', 200), DiscordRpcProtocol.MaxDetailsLength);
        Assert.Equal(DiscordRpcProtocol.MaxDetailsLength, result.Length);
        Assert.EndsWith("…", result);
    }

    [Fact]
    public void SetActivityPayloadHasExpectedShape()
    {
        var json = DiscordRpcProtocol.CreateSetActivityPayload(
            Environment.ProcessId,
            new DiscordActivity("Crosshair: Test", "Overlay active"),
            1_700_000_000);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var args = root.GetProperty("args");
        var activity = args.GetProperty("activity");

        Assert.Equal("SET_ACTIVITY", root.GetProperty("cmd").GetString());
        Assert.Equal(Environment.ProcessId, args.GetProperty("pid").GetInt32());
        Assert.Equal("Crosshair: Test", activity.GetProperty("details").GetString());
        Assert.Equal("Overlay active", activity.GetProperty("state").GetString());
        Assert.True(activity.GetProperty("instance").GetBoolean());
        Assert.Equal(1_700_000_000, activity.GetProperty("timestamps").GetProperty("start").GetInt64());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("nonce").GetString()));
    }

    [Fact]
    public void BuildActivityIncludesApplicationIconAndName()
    {
        var settings = new AppSettings { OverlayEnabled = true, ActivePresetName = "Dot" };
        var activity = DiscordRpcProtocol.BuildActivity(settings, overlayVisible: true);

        Assert.Equal("Nişangah: Dot", activity.Details);
        Assert.Equal("Katman etkin", activity.State);
        Assert.Equal(DiscordRpcProtocol.LargeImageAssetKey, activity.LargeImageKey);
        Assert.Equal("Brosshair", activity.LargeImageText);
    }

    [Fact]
    public void SetActivityPayloadIncludesAssetsWhenProvided()
    {
        var json = DiscordRpcProtocol.CreateSetActivityPayload(
            1,
            new DiscordActivity("Nişangah: Dot", "Katman etkin", "brosshair", "Brosshair"));

        using var document = JsonDocument.Parse(json);
        var assets = document.RootElement.GetProperty("args").GetProperty("activity").GetProperty("assets");

        Assert.Equal("brosshair", assets.GetProperty("large_image").GetString());
        Assert.Equal("Brosshair", assets.GetProperty("large_text").GetString());
    }

    [Fact]
    public void SetActivityPayloadOmitsAssetsWhenNotProvided()
    {
        var json = DiscordRpcProtocol.CreateSetActivityPayload(
            1,
            new DiscordActivity("Nişangah: Dot", "Katman etkin"));

        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.GetProperty("args").GetProperty("activity").TryGetProperty("assets", out _));
    }

    [Fact]
    public void SetActivityPayloadOmitsTimestampsWhenNotProvided()
    {
        var json = DiscordRpcProtocol.CreateSetActivityPayload(
            1,
            new DiscordActivity("Crosshair: Test", "Overlay off"));

        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.GetProperty("args").GetProperty("activity").TryGetProperty("timestamps", out _));
    }

    [Fact]
    public void FrameRoundTripsOpcodeAndPayload()
    {
        var frame = DiscordRpcProtocol.CreateFrame(DiscordRpcProtocol.OpcodeFrame, "{\"cmd\":\"PING\"}");

        Assert.Equal(DiscordRpcProtocol.OpcodeFrame, BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(0, 4)));
        Assert.Equal(frame.Length - 8, BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(4, 4)));
        Assert.True(DiscordRpcProtocol.TryParseFrame(frame, out var opcode, out var json, out var consumed));
        Assert.Equal(DiscordRpcProtocol.OpcodeFrame, opcode);
        Assert.Equal("{\"cmd\":\"PING\"}", json);
        Assert.Equal(frame.Length, consumed);
    }

    [Fact]
    public void IncompleteFrameIsRejected()
    {
        var frame = DiscordRpcProtocol.CreateFrame(DiscordRpcProtocol.OpcodeHandshake, "{\"v\":1}");

        Assert.False(DiscordRpcProtocol.TryParseFrame(frame.AsSpan(0, 8), out _, out _, out _));
        Assert.False(DiscordRpcProtocol.TryParseFrame(frame.AsSpan(0, frame.Length - 1), out _, out _, out _));
        Assert.False(DiscordRpcProtocol.TryParseFrame([], out _, out _, out _));
    }

    [Fact]
    public void NegativeOrOversizedFrameLengthIsRejected()
    {
        var buffer = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, DiscordRpcProtocol.OpcodeFrame);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(4), -1);
        Assert.False(DiscordRpcProtocol.TryParseFrame(buffer, out _, out _, out _));

        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(4), 1_000_001);
        Assert.False(DiscordRpcProtocol.TryParseFrame(buffer, out _, out _, out _));
    }

    [Fact]
    public void CreateFrameRejectsNullJson()
    {
        Assert.Throws<ArgumentNullException>(() => DiscordRpcProtocol.CreateFrame(1, null!));
    }
}
