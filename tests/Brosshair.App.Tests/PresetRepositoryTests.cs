using System.Text.Json;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure;
using Brosshair.Infrastructure.Repositories;
using Brosshair.Infrastructure.Storage;

namespace Brosshair.App.Tests;

public class PresetRepositoryTests
{
    private static PresetRepository CreateRepository(TempDirectory temp, out TestLogger logger, out AppPaths paths)
    {
        paths = new AppPaths(temp.Path);
        logger = new TestLogger();
        return new PresetRepository(paths, new JsonFileStore(logger), logger);
    }

    private static Preset NewPreset(string name) => new()
    {
        Name = name,
        Category = PresetCategories.Custom,
        Description = "Test preset",
        Style = new CrosshairStyle { Length = 18, Thickness = 2, Gap = 4 }
    };

    [Fact]
    public async Task LoadWithoutFileReturnsBuiltInsAndNoCustom()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);

        await repository.LoadAsync();

        Assert.Empty(repository.CustomPresets);
        Assert.Equal(BuiltInPresetCatalog.Presets.Count, repository.GetAll().Count);
    }

    [Fact]
    public async Task SaveCustomPresetPersistsAndCanBeReloaded()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);

        var saved = await repository.SaveCustomAsync(NewPreset("My Crosshair"));

        Assert.True(File.Exists(paths.PresetsFile));
        Assert.Single(repository.CustomPresets);
        Assert.False(saved.IsBuiltIn);
        Assert.Equal("My Crosshair", repository.Find(saved.Id)!.Name);
        Assert.Equal(BuiltInPresetCatalog.Presets.Count + 1, repository.GetAll().Count);

        var reloaded = CreateRepository(temp, out _, out _);
        await reloaded.LoadAsync();
        Assert.Single(reloaded.CustomPresets);
        Assert.Equal("My Crosshair", reloaded.CustomPresets[0].Name);
    }

    [Fact]
    public async Task SavingSameIdUpdatesInsteadOfDuplicating()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var saved = await repository.SaveCustomAsync(NewPreset("Original"));

        saved.Name = "Updated";
        var updated = await repository.SaveCustomAsync(saved);

        Assert.Single(repository.CustomPresets);
        Assert.Equal(saved.Id, updated.Id);
        Assert.Equal("Updated", repository.Find(updated.Id)!.Name);
    }

    [Fact]
    public async Task DuplicateCustomNameIsRejectedCaseInsensitively()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        await repository.SaveCustomAsync(NewPreset("One"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.SaveCustomAsync(NewPreset("one")));
    }

    [Fact]
    public async Task BuiltInPresetCannotBeOverwritten()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var builtIn = repository.BuiltIns[0].Clone();

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.SaveCustomAsync(builtIn));
    }

    [Fact]
    public async Task CustomPresetWithBuiltInIdReceivesNewId()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var builtInId = repository.BuiltIns[0].Id;
        var preset = NewPreset("A different crosshair");
        preset.Id = builtInId;

        var saved = await repository.SaveCustomAsync(preset);

        Assert.NotEqual(builtInId, saved.Id);
        Assert.NotNull(repository.Find(saved.Id));
    }

    [Fact]
    public async Task DeleteCustomPresetRemovesIt()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var saved = await repository.SaveCustomAsync(NewPreset("Delete me"));

        await repository.DeleteCustomAsync(saved.Id);

        Assert.Empty(repository.CustomPresets);
        Assert.Null(repository.Find(saved.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.DeleteCustomAsync(saved.Id));
    }

    [Fact]
    public async Task BuiltInPresetCannotBeDeleted()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.DeleteCustomAsync(repository.BuiltIns[0].Id));
    }

    [Fact]
    public async Task FindReturnsBuiltInCustomAndNull()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var saved = await repository.SaveCustomAsync(NewPreset("Find me"));

        Assert.NotNull(repository.Find(repository.BuiltIns[0].Id));
        Assert.NotNull(repository.Find(saved.Id));
        Assert.NotNull(repository.Find(saved.Id.ToUpperInvariant()));
        Assert.Null(repository.Find("missing"));
        Assert.Null(repository.Find(""));
    }

    [Fact]
    public async Task ImportAddsPresetsAndRenamesNameCollisions()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var json = PresetSerializer.SerializePreset(NewPreset("Imported"));

        var first = await repository.ImportAsync(json);
        var second = await repository.ImportAsync(json);

        Assert.Equal(new PresetImportResult(1, 0), first);
        Assert.Equal(new PresetImportResult(1, 1), second);
        Assert.Equal(2, repository.CustomPresets.Count);
        Assert.Contains(repository.CustomPresets, preset => preset.Name == "Imported");
        Assert.Contains(repository.CustomPresets, preset => preset.Name == "Imported (2)");
    }

    [Fact]
    public async Task ImportShareCodeAddsCustomPresetAndReturnsStoredCopy()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);
        var code = PresetShareCode.Create(NewPreset("Shared"));

        var imported = await repository.ImportShareCodeAsync(code);

        Assert.False(imported.IsBuiltIn);
        Assert.Equal("Shared", imported.Name);
        Assert.NotNull(repository.Find(imported.Id));
        Assert.Single(repository.CustomPresets);
        Assert.True(File.Exists(paths.PresetsFile));

        var reloaded = CreateRepository(temp, out _, out _);
        await reloaded.LoadAsync();
        Assert.Single(reloaded.CustomPresets);
        Assert.Equal("Shared", reloaded.CustomPresets[0].Name);
    }

    [Fact]
    public async Task ImportingTheSameShareCodeTwiceRenamesAndRegeneratesIds()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var code = PresetShareCode.Create(NewPreset("Shared twice"));

        var first = await repository.ImportShareCodeAsync(code);
        var second = await repository.ImportShareCodeAsync(code);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal("Shared twice", first.Name);
        Assert.Equal("Shared twice (2)", second.Name);
        Assert.Equal(2, repository.CustomPresets.Count);
    }

    [Fact]
    public async Task InvalidShareCodeIsRejectedBeforeWriting()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);

        await Assert.ThrowsAsync<PresetImportException>(() => repository.ImportShareCodeAsync("BRX1.broken.code"));

        Assert.Empty(repository.CustomPresets);
        Assert.False(File.Exists(paths.PresetsFile));
    }

    [Fact]
    public async Task ExportIncludesBuiltInsOnlyWhenRequested()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        await repository.SaveCustomAsync(NewPreset("Exported"));

        var allPath = temp.Combine("all.json");
        await repository.ExportAsync(allPath, includeBuiltIns: true);
        using (var document = JsonDocument.Parse(await File.ReadAllTextAsync(allPath)))
        {
            Assert.Equal(BuiltInPresetCatalog.Presets.Count + 1, document.RootElement.GetProperty("presets").GetArrayLength());
        }

        var customPath = temp.Combine("custom.json");
        await repository.ExportAsync(customPath, includeBuiltIns: false);
        using (var document = JsonDocument.Parse(await File.ReadAllTextAsync(customPath)))
        {
            Assert.Equal(1, document.RootElement.GetProperty("presets").GetArrayLength());
        }
    }

    [Fact]
    public async Task ChangedEventFiresForSaveImportAndDelete()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out _);
        var changes = 0;
        repository.Changed += (_, _) => changes++;

        var saved = await repository.SaveCustomAsync(NewPreset("Event"));
        var json = PresetSerializer.SerializePreset(NewPreset("Imported"));
        await repository.ImportAsync(json);
        await repository.DeleteCustomAsync(saved.Id);

        Assert.Equal(3, changes);
    }

    [Fact]
    public async Task MalformedPresetFileIsQuarantined()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);
        Directory.CreateDirectory(paths.RootDirectory);
        await File.WriteAllTextAsync(paths.PresetsFile, "{ this is not json");

        await repository.LoadAsync();

        Assert.Empty(repository.CustomPresets);
        Assert.NotEmpty(Directory.GetFiles(paths.RootDirectory, "presets.json.corrupt-*"));
    }

    [Fact]
    public async Task InvalidCustomPresetIsRejectedBeforeSaving()
    {
        using var temp = new TempDirectory();
        var repository = CreateRepository(temp, out _, out var paths);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.SaveCustomAsync(NewPreset("   ")));

        Assert.False(File.Exists(paths.PresetsFile));
    }
}
