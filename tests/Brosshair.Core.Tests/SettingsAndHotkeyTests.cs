using Brosshair.Core.Models;

namespace Brosshair.Core.Tests;

public class AppSettingsTests
{
    [Fact]
    public void DefaultsMatchApplicationExpectations()
    {
        var settings = new AppSettings();

        Assert.Equal(AppSettings.CurrentSchemaVersion, settings.SchemaVersion);
        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Equal("#7C5CFC", settings.AccentHex);
        Assert.True(settings.UseMica);
        Assert.True(settings.OverlayEnabled);
        Assert.True(settings.MinimizeToTray);
        Assert.True(settings.CloseToTray);
        Assert.True(settings.ShowTrayIcon);
        Assert.True(settings.DiscordRpcEnabled);
        Assert.Equal(new HotkeyDefinition(HotkeyModifiers.Control | HotkeyModifiers.Alt, "F8"), settings.Hotkeys.ToggleOverlay);
        Assert.Equal(new HotkeyDefinition(HotkeyModifiers.Control | HotkeyModifiers.Alt, "F9"), settings.Hotkeys.HideOverlay);
        Assert.True(settings.Style.ShowLeft);
        Assert.True(settings.Style.HasVisibleGeometry);
    }

    [Fact]
    public void CloneIsDeepAndIndependent()
    {
        var original = new AppSettings
        {
            FavoritePresetIds = ["a"],
            RecentPresetIds = ["b"],
            Style = new CrosshairStyle { Color = new RgbColor(1, 2, 3) },
            Hotkeys = new HotkeySettings
            {
                ToggleOverlay = new HotkeyDefinition(HotkeyModifiers.Control, "F1")
            }
        };

        var clone = original.Clone();
        clone.FavoritePresetIds.Add("c");
        clone.RecentPresetIds.Add("d");
        clone.Style.Color = new RgbColor(9, 9, 9);
        clone.Hotkeys.ToggleOverlay = new HotkeyDefinition(HotkeyModifiers.Shift, "F2");

        Assert.Equal(new[] { "a" }, original.FavoritePresetIds);
        Assert.Equal(new[] { "b" }, original.RecentPresetIds);
        Assert.Equal(new RgbColor(1, 2, 3), original.Style.Color);
        Assert.Equal("F1", original.Hotkeys.ToggleOverlay.Key);
    }

    [Fact]
    public void NormalizeRepairsInvalidValues()
    {
        var settings = new AppSettings
        {
            AccentHex = "not-a-color",
            OverlayOffsetX = 5000,
            OverlayOffsetY = -5000,
            FavoritePresetIds = ["a", "a", " ", "b"],
            RecentPresetIds = Enumerable.Range(0, 20).Select(i => i.ToString()).ToList(),
            Style = new CrosshairStyle { Length = 9999, Thickness = -1, OffsetX = 9999, OffsetY = -9999 },
            Hotkeys = new HotkeySettings
            {
                ToggleOverlay = new HotkeyDefinition(HotkeyModifiers.Control, " f8 "),
                HideOverlay = null!
            }
        };

        settings.Normalize();

        Assert.Equal("#7C5CFC", settings.AccentHex);
        Assert.Equal(2000, settings.OverlayOffsetX);
        Assert.Equal(-2000, settings.OverlayOffsetY);
        Assert.Equal(new[] { "a", "b" }, settings.FavoritePresetIds);
        Assert.Equal(12, settings.RecentPresetIds.Count);
        Assert.Equal(CrosshairStyle.MaxLength, settings.Style.Length);
        Assert.Equal(CrosshairStyle.MinThickness, settings.Style.Thickness);
        Assert.Equal(2000, settings.Style.OffsetX);
        Assert.Equal(-2000, settings.Style.OffsetY);
        Assert.Equal("F8", settings.Hotkeys.ToggleOverlay.Key);
        Assert.Equal(HotkeyModifiers.Control, settings.Hotkeys.ToggleOverlay.Modifiers);
        Assert.True(settings.Hotkeys.HideOverlay.IsEmpty);
    }

    [Fact]
    public void NormalizeCreatesMissingCollectionsAndObjects()
    {
        var settings = new AppSettings
        {
            Style = null!,
            Hotkeys = null!,
            FavoritePresetIds = null!,
            RecentPresetIds = null!
        };

        settings.Normalize();

        Assert.NotNull(settings.Style);
        Assert.NotNull(settings.Hotkeys);
        Assert.NotNull(settings.FavoritePresetIds);
        Assert.NotNull(settings.RecentPresetIds);
        Assert.Equal(AppSettings.CurrentSchemaVersion, settings.SchemaVersion);
    }

    [Fact]
    public void NormalizeKeepsValidAccent()
    {
        var settings = new AppSettings { AccentHex = "#12AB34" };
        settings.Normalize();
        Assert.Equal("#12AB34", settings.AccentHex);
    }
}

public class HotkeyTests
{
    [Fact]
    public void DisplayListsModifiersInStableOrder()
    {
        var hotkey = new HotkeyDefinition(
            HotkeyModifiers.Win | HotkeyModifiers.Shift | HotkeyModifiers.Alt | HotkeyModifiers.Control,
            "f8");

        Assert.Equal("Ctrl + Alt + Shift + Win + F8", hotkey.Display());
    }

    [Fact]
    public void EmptyHotkeyDisplaysNotSet()
    {
        Assert.Equal("Atanmadı", HotkeyDefinition.Empty.Display());
        Assert.True(HotkeyDefinition.Empty.IsEmpty);
    }

    [Fact]
    public void NormalizeTrimsAndUppercasesKey()
    {
        var normalized = new HotkeyDefinition(HotkeyModifiers.Alt, " f8 ").Normalize();
        Assert.Equal("F8", normalized.Key);
        Assert.Equal(HotkeyModifiers.Alt, normalized.Modifiers);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("1")]
    [InlineData("F1")]
    [InlineData("F24")]
    [InlineData("Space")]
    [InlineData("PageUp")]
    [InlineData("PrintScreen")]
    public void SupportedKeysAreRecognized(string key)
    {
        Assert.True(HotkeyRules.IsSupportedKey(key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("F25")]
    [InlineData("Escape")]
    [InlineData("Ctrl")]
    public void UnsupportedKeysAreRejected(string key)
    {
        Assert.False(HotkeyRules.IsSupportedKey(key));
    }

    [Fact]
    public void ValidFunctionKeyNeedsNoModifier()
    {
        Assert.True(HotkeyRules.TryValidate(new HotkeyDefinition(HotkeyModifiers.None, "F8"), out var error));
        Assert.Null(error);
    }

    [Fact]
    public void LetterWithoutModifierIsRejected()
    {
        Assert.False(HotkeyRules.TryValidate(new HotkeyDefinition(HotkeyModifiers.None, "A"), out var error));
        Assert.Contains("Ctrl", error);
    }

    [Fact]
    public void NullEmptyAndUnsupportedHotkeysAreRejected()
    {
        Assert.False(HotkeyRules.TryValidate(null, out _));
        Assert.False(HotkeyRules.TryValidate(HotkeyDefinition.Empty, out _));
        Assert.False(HotkeyRules.TryValidate(new HotkeyDefinition(HotkeyModifiers.Control, "Nope"), out _));
    }

    [Fact]
    public void CtrlAltDeleteIsReserved()
    {
        Assert.False(HotkeyRules.TryValidate(
            new HotkeyDefinition(HotkeyModifiers.Control | HotkeyModifiers.Alt, "Delete"),
            out var error));
        Assert.Contains("ayrılmıştır", error);
    }

    [Fact]
    public void DuplicateHotkeysAreDetectedCaseInsensitively()
    {
        var hotkeys = new (string, HotkeyDefinition)[]
        {
            ("First", new HotkeyDefinition(HotkeyModifiers.Control | HotkeyModifiers.Alt, "f8")),
            ("Second", new HotkeyDefinition(HotkeyModifiers.Control | HotkeyModifiers.Alt, "F8"))
        };

        Assert.True(HotkeyRules.TryFindDuplicate(hotkeys, out var duplicate));
        Assert.Contains("First", duplicate);
        Assert.Contains("Second", duplicate);
    }

    [Fact]
    public void DifferentModifiersAreNotDuplicatesAndEmptyShortcutsAreIgnored()
    {
        var hotkeys = new (string, HotkeyDefinition)[]
        {
            ("First", new HotkeyDefinition(HotkeyModifiers.Control, "F8")),
            ("Second", new HotkeyDefinition(HotkeyModifiers.Alt, "F8")),
            ("Empty", HotkeyDefinition.Empty)
        };

        Assert.False(HotkeyRules.TryFindDuplicate(hotkeys, out _));
    }

    [Theory]
    [InlineData("A", 0x41)]
    [InlineData("z", 0x5A)]
    [InlineData("1", 0x31)]
    [InlineData("F1", 0x70)]
    [InlineData("F24", 0x87)]
    [InlineData("Space", 0x20)]
    [InlineData("Tab", 0x09)]
    [InlineData("Insert", 0x2D)]
    [InlineData("Delete", 0x2E)]
    [InlineData("Home", 0x24)]
    [InlineData("End", 0x23)]
    [InlineData("PageUp", 0x21)]
    [InlineData("PageDown", 0x22)]
    [InlineData("PrintScreen", 0x2C)]
    [InlineData("Pause", 0x13)]
    public void ToVirtualKeyMapsSupportedKeys(string key, int expected)
    {
        Assert.Equal(expected, HotkeyRules.ToVirtualKey(key));
    }

    [Theory]
    [InlineData(0x41, "A")]
    [InlineData(0x5A, "Z")]
    [InlineData(0x39, "9")]
    [InlineData(0x70, "F1")]
    [InlineData(0x87, "F24")]
    [InlineData(0x20, "Space")]
    [InlineData(0x2C, "PrintScreen")]
    public void FromVirtualKeyMapsKnownKeys(int virtualKey, string expected)
    {
        Assert.Equal(expected, HotkeyRules.FromVirtualKey(virtualKey));
    }

    [Fact]
    public void FromVirtualKeyReturnsNullForUnknownKey()
    {
        Assert.Null(HotkeyRules.FromVirtualKey(0x01));
    }

    [Fact]
    public void ToVirtualKeyReturnsZeroForUnsupportedKey()
    {
        Assert.Equal(0, HotkeyRules.ToVirtualKey("Nope"));
    }
}
