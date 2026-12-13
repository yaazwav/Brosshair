namespace Brosshair.Core.Models;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8
}

/// <summary>A keyboard shortcut stored as modifiers + a supported key name.</summary>
public sealed record HotkeyDefinition(HotkeyModifiers Modifiers, string Key)
{
    public static HotkeyDefinition Empty => new(HotkeyModifiers.None, string.Empty);

    public bool IsEmpty => string.IsNullOrWhiteSpace(Key);

    public HotkeyDefinition Normalize() => new(Modifiers, (Key ?? string.Empty).Trim().ToUpperInvariant());

    public string Display()
    {
        if (IsEmpty) return "Atanmadı";
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(Key.ToUpperInvariant());
        return string.Join(" + ", parts);
    }

    public override string ToString() => Display();
}

public static class HotkeyRules
{
    public static readonly IReadOnlyList<string> SupportedKeys = BuildSupportedKeys();

    private static string[] BuildSupportedKeys()
    {
        var keys = new List<string>();
        for (var c = 'A'; c <= 'Z'; c++) keys.Add(c.ToString());
        for (var i = 0; i <= 9; i++) keys.Add(i.ToString());
        for (var i = 1; i <= 24; i++) keys.Add($"F{i}");
        keys.AddRange(["Space", "Insert", "Delete", "Home", "End", "PageUp", "PageDown", "Tab", "PrintScreen", "Pause"]);
        return keys.ToArray();
    }

    public static bool IsSupportedKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        return SupportedKeys.Contains(key.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public static bool TryValidate(HotkeyDefinition? hotkey, out string? error)
    {
        error = null;
        if (hotkey is null || hotkey.IsEmpty)
        {
            error = "Bir tuş gerekli.";
            return false;
        }
        if (!IsSupportedKey(hotkey.Key))
        {
            error = $"'{hotkey.Key}' desteklenen bir tuş değil.";
            return false;
        }
        var key = hotkey.Key.Trim().ToUpperInvariant();
        var letterOrDigit = (key.Length == 1 && char.IsLetterOrDigit(key[0]));
        if (letterOrDigit && hotkey.Modifiers == HotkeyModifiers.None)
        {
            error = "Harfler ve rakamlar, normal yazmayı engellememek için Ctrl, Alt, Shift veya Win gerektirir.";
            return false;
        }
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt) && hotkey.Modifiers.HasFlag(HotkeyModifiers.Control) && key == "DELETE")
        {
            error = "Ctrl + Alt + Delete Windows tarafından ayrılmıştır.";
            return false;
        }
        return true;
    }

    /// <summary>Returns the duplicate shortcut pair, if any. Empty shortcuts are ignored.</summary>
    public static bool TryFindDuplicate(IEnumerable<(string Name, HotkeyDefinition Hotkey)> hotkeys, out string? duplicate)
    {
        duplicate = null;
        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, hotkey) in hotkeys)
        {
            if (hotkey.IsEmpty) continue;
            var normalized = hotkey.Normalize();
            var key = $"{normalized.Modifiers}:{normalized.Key}";
            if (seen.TryGetValue(key, out var first))
            {
                duplicate = $"{first} ve {name} aynı kısayolu kullanıyor: {normalized.Display()}.";
                return true;
            }
            seen[key] = name;
        }
        return false;
    }

    /// <summary>Converts a shortcut to a Windows virtual-key code.</summary>
    public static int ToVirtualKey(string key)
    {
        var normalized = key.Trim().ToUpperInvariant();
        if (normalized.Length == 1 && char.IsLetterOrDigit(normalized[0])) return normalized[0];
        if (normalized.StartsWith('F') && int.TryParse(normalized[1..], out var fn) && fn is >= 1 and <= 24)
            return 0x70 + fn - 1;
        return normalized switch
        {
            "SPACE" => 0x20,
            "TAB" => 0x09,
            "INSERT" => 0x2D,
            "DELETE" => 0x2E,
            "HOME" => 0x24,
            "END" => 0x23,
            "PAGEUP" => 0x21,
            "PAGEDOWN" => 0x22,
            "PRINTSCREEN" => 0x2C,
            "PAUSE" => 0x13,
            _ => 0
        };
    }

    /// <summary>Fallback parser used when capturing keys in the shortcut editor.</summary>
    public static string? FromVirtualKey(int virtualKey)
    {
        if (virtualKey is >= 0x41 and <= 0x5A) return ((char)virtualKey).ToString();
        if (virtualKey is >= 0x30 and <= 0x39) return ((char)virtualKey).ToString();
        if (virtualKey is >= 0x70 and <= 0x87) return $"F{virtualKey - 0x70 + 1}";
        return virtualKey switch
        {
            0x20 => "Space",
            0x09 => "Tab",
            0x2D => "Insert",
            0x2E => "Delete",
            0x24 => "Home",
            0x23 => "End",
            0x21 => "PageUp",
            0x22 => "PageDown",
            0x2C => "PrintScreen",
            0x13 => "Pause",
            _ => null
        };
    }
}
