using Brosshair.Core.Models;

namespace Brosshair.Core.Services;

/// <summary>Pure, testable library filtering used by the Library page.</summary>
public static class PresetFilter
{
    public static IReadOnlyList<Preset> Apply(
        IEnumerable<Preset> presets,
        string? search = null,
        string? category = null,
        bool favoritesOnly = false,
        IReadOnlyCollection<string>? favoriteIds = null,
        IReadOnlyCollection<string>? recentIds = null)
    {
        ArgumentNullException.ThrowIfNull(presets);
        IEnumerable<Preset> query = presets;

        var favorites = favoriteIds is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(favoriteIds, StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(category) &&
            !string.Equals(category, PresetCategories.All, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(category, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => string.Equals(p.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        if (favoritesOnly || string.Equals(category, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase))
            query = query.Where(p => favorites.Contains(p.Id));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var recentOrder = recentIds is null
            ? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            : recentIds.Select((id, index) => (id, index))
                .GroupBy(x => x.id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().index, StringComparer.OrdinalIgnoreCase);

        return query
            .OrderByDescending(p => recentOrder.ContainsKey(p.Id))
            .ThenBy(p => recentOrder.TryGetValue(p.Id, out var index) ? index : int.MaxValue)
            .ThenByDescending(p => favorites.Contains(p.Id))
            .ThenBy(p => p.SortOrder)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static int CountInCategory(IEnumerable<Preset> presets, string category, IReadOnlyCollection<string>? favoriteIds)
    {
        var list = presets.ToList();
        if (string.Equals(category, PresetCategories.All, StringComparison.OrdinalIgnoreCase)) return list.Count;
        if (string.Equals(category, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase))
            return favoriteIds is null ? 0 : list.Count(p => favoriteIds.Contains(p.Id, StringComparer.OrdinalIgnoreCase));
        return list.Count(p => string.Equals(p.Category, category, StringComparison.OrdinalIgnoreCase));
    }
}
