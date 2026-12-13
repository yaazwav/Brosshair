using System.Text.Json;
using Brosshair.Core.Models;
using Brosshair.Infrastructure;
using Brosshair.Infrastructure.Repositories;
using Brosshair.Infrastructure.Storage;

namespace Brosshair.App.Tests;

public class SettingsRepositoryTests
{
    private static SettingsRepository CreateRepository(TempDirectory temp, out TestLogger logger, out AppPaths paths)
    {
        paths = new AppPaths(temp.Path);
        logger = new TestLogger();
        return new SettingsRepository(paths, new JsonFileStore(logger), logger);
    }

    [Fact]
    public async Task LoadWithoutFileReturnsDefaults()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out var logger, out _);

        var settings = await repository.LoadAsync();

        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Equal("#7C5CFC", settings.AccentHex);
        Assert.Contains(logger.Messages, message => message.Contains("No settings file"));
    }

    [Fact]
    public async Task SaveAndLoadRoundTripsSettings()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);
        var settings = new AppSettings
        {
            Theme = ThemeMode.Dark,
            AccentHex = "#112233",
            UseMica = false,
            OverlayEnabled = false,
            DiscordRpcEnabled = true,
            Style = new CrosshairStyle { Length = 24, Thickness = 3, Color = new RgbColor(1, 2, 3) },
            Hotkeys = new HotkeySettings
            {
                ToggleOverlay = new HotkeyDefinition(HotkeyModifiers.Shift, "F10")
            }
        };

        await repository.SaveAsync(settings);
        var loaded = await repository.LoadAsync();

        Assert.True(File.Exists(paths.SettingsFile));
        Assert.Equal(ThemeMode.Dark, loaded.Theme);
        Assert.Equal("#112233", loaded.AccentHex);
        Assert.False(loaded.UseMica);
        Assert.False(loaded.OverlayEnabled);
        Assert.True(loaded.DiscordRpcEnabled);
        Assert.Equal(24, loaded.Style.Length);
        Assert.Equal(3, loaded.Style.Thickness);
        Assert.Equal(new RgbColor(1, 2, 3), loaded.Style.Color);
        Assert.Equal("F10", loaded.Hotkeys.ToggleOverlay.Key);
        Assert.Equal(HotkeyModifiers.Shift, loaded.Hotkeys.ToggleOverlay.Modifiers);
    }

    [Fact]
    public async Task LoadNormalizesMalformedPersistedValues()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);
        Directory.CreateDirectory(paths.RootDirectory);
        var json = """
        {
          "schemaVersion": 1,
          "theme": 1,
          "accentHex": "not-a-color",
          "overlayOffsetX": 9999,
          "overlayOffsetY": -9999,
          "favoritePresetIds": ["a", "a", " ", "b"],
          "recentPresetIds": ["1","2","3","4","5","6","7","8","9","10","11","12","13","14"],
          "style": { "length": 9999, "thickness": -1, "offsetX": 9999, "offsetY": -9999 }
        }
        """;
        await File.WriteAllTextAsync(paths.SettingsFile, json);

        var loaded = await repository.LoadAsync();

        Assert.Equal(ThemeMode.Dark, loaded.Theme);
        Assert.Equal("#7C5CFC", loaded.AccentHex);
        Assert.Equal(2000, loaded.OverlayOffsetX);
        Assert.Equal(-2000, loaded.OverlayOffsetY);
        Assert.Equal(new[] { "a", "b" }, loaded.FavoritePresetIds);
        Assert.Equal(12, loaded.RecentPresetIds.Count);
        Assert.Equal("12", loaded.RecentPresetIds[^1]);
        Assert.Equal(CrosshairStyle.MaxLength, loaded.Style.Length);
        Assert.Equal(CrosshairStyle.MinThickness, loaded.Style.Thickness);
        Assert.Equal(2000, loaded.Style.OffsetX);
        Assert.Equal(-2000, loaded.Style.OffsetY);
    }

    [Fact]
    public async Task SaveNormalizesAndStampsLastModified()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var settings = new AppSettings
        {
            SchemaVersion = 0,
            AccentHex = "invalid",
            LastModifiedUtc = DateTimeOffset.MinValue
        };

        var before = DateTimeOffset.UtcNow;
        await repository.SaveAsync(settings);
        var loaded = await repository.LoadAsync();

        Assert.Equal(AppSettings.CurrentSchemaVersion, loaded.SchemaVersion);
        Assert.Equal("#7C5CFC", loaded.AccentHex);
        Assert.True(loaded.LastModifiedUtc >= before);
    }

    [Fact]
    public async Task ResetRestoresDefaultsAndArchivesCurrentFile()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);
        await repository.SaveAsync(new AppSettings { Theme = ThemeMode.Dark, AccentHex = "#010203" });

        var defaults = await repository.ResetAsync();
        var loaded = await repository.LoadAsync();

        Assert.Equal(ThemeMode.System, defaults.Theme);
        Assert.Equal("#7C5CFC", defaults.AccentHex);
        Assert.Equal(ThemeMode.System, loaded.Theme);
        Assert.NotEmpty(Directory.GetFiles(paths.BackupDirectory, "settings-*.json"));
    }

    [Fact]
    public async Task ApplyBackupReadsStringEnumsAndPersistsThem()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var backupPath = temp.Combine("backup.json");
        var source = new AppSettings
        {
            Theme = ThemeMode.Light,
            AccentHex = "#ABCDEF",
            DiscordRpcEnabled = true
        };
        await File.WriteAllTextAsync(backupPath, JsonSerializer.Serialize(source, SettingsRepository.CreateOptions()));

        var applied = await repository.ApplyBackupAsync(backupPath);
        var loaded = await repository.LoadAsync();

        Assert.Equal(ThemeMode.Light, applied.Theme);
        Assert.Equal(ThemeMode.Light, loaded.Theme);
        Assert.Equal("#ABCDEF", loaded.AccentHex);
        Assert.True(loaded.DiscordRpcEnabled);
    }

    [Fact]
    public void SettingsPathPointsAtSettingsFile()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);
        Assert.Equal(paths.SettingsFile, repository.SettingsPath);
    }
}
