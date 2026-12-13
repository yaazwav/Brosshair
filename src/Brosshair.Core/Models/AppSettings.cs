namespace Brosshair.Core.Models;

public enum ThemeMode
{
    Light,
    Dark,
    System
}

public sealed class HotkeySettings
{
    public HotkeyDefinition ToggleOverlay { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, "F8");
    public HotkeyDefinition HideOverlay { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, "F9");

    public HotkeySettings Clone() => new()
    {
        ToggleOverlay = ToggleOverlay with { },
        HideOverlay = HideOverlay with { }
    };

    public IEnumerable<(string Name, HotkeyDefinition Hotkey)> Entries()
    {
        yield return ("Katmanı aç / kapat", ToggleOverlay);
        yield return ("Katmanı göster / gizle", HideOverlay);
    }
}

/// <summary>Everything persisted between sessions. JSON serialized with defaults for forward compatibility.</summary>
public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public string AccentHex { get; set; } = "#7C5CFC";
    public bool UseMica { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool OverlayEnabled { get; set; } = true;
    public bool OverlayHidden { get; set; }
    public string? MonitorDeviceId { get; set; }
    public double OverlayOffsetX { get; set; }
    public double OverlayOffsetY { get; set; }
    public bool StartWithWindows { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool CloseToTray { get; set; } = true;
    public bool ShowTrayIcon { get; set; } = true;
    public bool HideOnStartup { get; set; }
    public bool DiscordRpcEnabled { get; set; } = true;
    public HotkeySettings Hotkeys { get; set; } = new();
    public CrosshairStyle Style { get; set; } = CrosshairStyle.CreateDefault();
    public string? ActivePresetId { get; set; }
    public string? ActivePresetName { get; set; }
    public List<string> FavoritePresetIds { get; set; } = new();
    public List<string> RecentPresetIds { get; set; } = new();
    public DateTimeOffset LastModifiedUtc { get; set; } = DateTimeOffset.UtcNow;

    public AppSettings Clone() => new()
    {
        SchemaVersion = SchemaVersion,
        Theme = Theme,
        AccentHex = AccentHex,
        UseMica = UseMica,
        ReducedMotion = ReducedMotion,
        OverlayEnabled = OverlayEnabled,
        OverlayHidden = OverlayHidden,
        MonitorDeviceId = MonitorDeviceId,
        OverlayOffsetX = OverlayOffsetX,
        OverlayOffsetY = OverlayOffsetY,
        StartWithWindows = StartWithWindows,
        MinimizeToTray = MinimizeToTray,
        CloseToTray = CloseToTray,
        ShowTrayIcon = ShowTrayIcon,
        HideOnStartup = HideOnStartup,
        DiscordRpcEnabled = DiscordRpcEnabled,
        Hotkeys = Hotkeys.Clone(),
        Style = Style.Clone(),
        ActivePresetId = ActivePresetId,
        ActivePresetName = ActivePresetName,
        FavoritePresetIds = [.. FavoritePresetIds],
        RecentPresetIds = [.. RecentPresetIds],
        LastModifiedUtc = LastModifiedUtc
    };

    /// <summary>Sanitizes values loaded from disk so malformed input never crashes the app.</summary>
    public void Normalize()
    {
        if (!RgbColor.TryParse(AccentHex, out _)) AccentHex = "#7C5CFC";
        Style ??= CrosshairStyle.CreateDefault();
        Style.ClampInPlace();
        Hotkeys ??= new HotkeySettings();
        Hotkeys.ToggleOverlay = (Hotkeys.ToggleOverlay ?? HotkeyDefinition.Empty).Normalize();
        Hotkeys.HideOverlay = (Hotkeys.HideOverlay ?? HotkeyDefinition.Empty).Normalize();
        FavoritePresetIds ??= new List<string>();
        RecentPresetIds ??= new List<string>();
        FavoritePresetIds = FavoritePresetIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        RecentPresetIds = RecentPresetIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().Take(12).ToList();
        OverlayOffsetX = Math.Clamp(OverlayOffsetX, -2000, 2000);
        OverlayOffsetY = Math.Clamp(OverlayOffsetY, -2000, 2000);
        if (SchemaVersion <= 0) SchemaVersion = CurrentSchemaVersion;
    }
}
