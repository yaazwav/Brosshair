using Brosshair.Core.Models;
using Brosshair.Core.Services;

namespace Brosshair.Core.Tests;

public class PresetFilterTests
{
    private static readonly Preset Alpha = new()
    {
        Id = "a",
        Name = "Alpha",
        Category = PresetCategories.Classic,
        Description = "White arms",
        SortOrder = 2
    };

    private static readonly Preset Bravo = new()
    {
        Id = "b",
        Name = "Bravo",
        Category = PresetCategories.Dot,
        Description = "Green dot",
        SortOrder = 1
    };

    private static readonly Preset Charlie = new()
    {
        Id = "c",
        Name = "Charlie",
        Category = PresetCategories.Classic,
        Description = "Contains a search token",
        SortOrder = 3
    };

    private static readonly Preset[] Presets = [Alpha, Bravo, Charlie];

    [Fact]
    public void SearchMatchesNameCategoryAndDescriptionIgnoringCase()
    {
        Assert.Equal(new[] { Charlie }, PresetFilter.Apply(Presets, search: "SEARCH"));
        Assert.Equal(new[] { Bravo }, PresetFilter.Apply(Presets, search: "green"));
        Assert.Equal(new[] { Alpha, Charlie }, PresetFilter.Apply(Presets, search: "classic"));
    }

    [Fact]
    public void CategoryFilterIsCaseInsensitive()
    {
        var result = PresetFilter.Apply(Presets, category: "classic");
        Assert.Equal(new[] { Alpha, Charlie }, result);
    }

    [Fact]
    public void FavoritesOnlyFiltersAndSortsFavoritesFirst()
    {
        var result = PresetFilter.Apply(Presets, favoritesOnly: true, favoriteIds: ["b"]);
        Assert.Equal(new[] { Bravo }, result);
    }

    [Fact]
    public void FavoritesCategoryIsEquivalentToFavoritesOnly()
    {
        var result = PresetFilter.Apply(Presets, category: PresetCategories.Favorites, favoriteIds: ["A", "C"]);
        Assert.Equal(new[] { Alpha, Charlie }, result);
    }

    [Fact]
    public void RecentPresetsComeFirstInProvidedOrder()
    {
        var result = PresetFilter.Apply(Presets, recentIds: ["c", "a"]);
        Assert.Equal(new[] { Charlie, Alpha, Bravo }, result);
    }

    [Fact]
    public void UnknownCategoryReturnsEmpty()
    {
        Assert.Empty(PresetFilter.Apply(Presets, category: "No Such Category"));
    }

    [Fact]
    public void CountInCategoryCountsAllFavoritesAndSpecificCategories()
    {
        Assert.Equal(3, PresetFilter.CountInCategory(Presets, PresetCategories.All, null));
        Assert.Equal(2, PresetFilter.CountInCategory(Presets, PresetCategories.Classic, null));
        Assert.Equal(1, PresetFilter.CountInCategory(Presets, PresetCategories.Dot, null));
        Assert.Equal(2, PresetFilter.CountInCategory(Presets, PresetCategories.Favorites, ["a", "c"]));
        Assert.Equal(0, PresetFilter.CountInCategory(Presets, "Unknown", null));
    }

    [Fact]
    public void NullPresetEnumerationThrows()
    {
        Assert.Throws<ArgumentNullException>(() => PresetFilter.Apply(null!));
    }
}
