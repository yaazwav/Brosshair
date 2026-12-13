using Brosshair.Infrastructure.Storage;

namespace Brosshair.App.Tests;

public class JsonFileStoreTests
{
    private sealed class Sample
    {
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    [Fact]
    public async Task SaveAndLoadRoundTripsValues()
    {
        using var temp = new TempDirectory();
        var store = new JsonFileStore(new TestLogger());
        var path = temp.Combine("data.json");

        await store.SaveAsync(path, new Sample { Name = "Brosshair", Value = 42 });
        var loaded = await store.LoadAsync<Sample>(path);

        Assert.True(File.Exists(path));
        Assert.NotNull(loaded);
        Assert.Equal("Brosshair", loaded!.Name);
        Assert.Equal(42, loaded.Value);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public async Task LoadReturnsNullForMissingFile()
    {
        using var temp = new TempDirectory();
        var store = new JsonFileStore(new TestLogger());

        Assert.Null(await store.LoadAsync<Sample>(temp.Combine("missing.json")));
    }

    [Fact]
    public async Task SecondSaveCreatesRollingBackup()
    {
        using var temp = new TempDirectory();
        var store = new JsonFileStore(new TestLogger());
        var path = temp.Combine("data.json");
        var backupDirectory = temp.Combine("backups");

        await store.SaveAsync(path, new Sample { Name = "first" }, backupDirectory);
        await store.SaveAsync(path, new Sample { Name = "second" }, backupDirectory);

        Assert.True(File.Exists(path + ".bak"));
        Assert.NotEmpty(Directory.GetFiles(backupDirectory, "*.json"));
        var loaded = await store.LoadAsync<Sample>(path);
        Assert.Equal("second", loaded!.Name);
    }

    [Fact]
    public async Task MalformedJsonIsQuarantinedAndReturnsDefault()
    {
        using var temp = new TempDirectory();
        var logger = new TestLogger();
        var store = new JsonFileStore(logger);
        var path = temp.Combine("data.json");
        await File.WriteAllTextAsync(path, "{ this is not json");

        var loaded = await store.LoadAsync<Sample>(path);

        Assert.Null(loaded);
        Assert.False(File.Exists(path));
        Assert.NotEmpty(Directory.GetFiles(temp.Path, "data.json.corrupt-*"));
        Assert.Contains(logger.Messages, message => message.Contains("unreadable"));
    }

    [Fact]
    public async Task SaveCreatesMissingParentDirectory()
    {
        using var temp = new TempDirectory();
        var store = new JsonFileStore(new TestLogger());
        var path = temp.Combine("nested", "deeper", "data.json");

        await store.SaveAsync(path, new Sample { Name = "nested" });

        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task SaveRejectsNullValue()
    {
        using var temp = new TempDirectory();
        var store = new JsonFileStore(new TestLogger());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            store.SaveAsync<Sample>(temp.Combine("data.json"), null!));
    }
}
