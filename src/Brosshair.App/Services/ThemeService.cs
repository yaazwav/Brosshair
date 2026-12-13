using System.Windows;
using System.Windows.Media;
using Brosshair.App.Interop;
using Brosshair.Core.Models;
using Brosshair.Infrastructure.Repositories;
using ThemeMode = Brosshair.Core.Models.ThemeMode;

namespace Brosshair.App.Services;

/// <summary>Swaps light/dark resource dictionaries, applies the accent and DWM Mica backdrop.</summary>
public sealed class ThemeService
{
    private readonly SettingsService _settings;
    private readonly SettingsRepository _repository;
    private Window? _window;
    private bool _micaActive;

    public ThemeService(SettingsService settings, SettingsRepository repository)
    {
        _settings = settings;
        _repository = repository;
    }

    public bool IsDark { get; private set; }
    public bool IsMicaActive => _micaActive;

    public void Apply()
    {
        var settings = _settings.Current;
        IsDark = settings.Theme switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => DwmHelper.IsSystemDarkTheme()
        };

        var application = Application.Current;
        if (application is null) return;

        var dictionaries = application.Resources.MergedDictionaries;
        var target = new Uri($"Themes/{(IsDark ? "Dark" : "Light")}.xaml", UriKind.Relative);
        var existing = dictionaries.FirstOrDefault(d =>
            d.Source?.OriginalString.Contains("Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) == true ||
            d.Source?.OriginalString.Contains("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase) == true);

        if (existing is not null)
        {
            var index = dictionaries.IndexOf(existing);
            dictionaries[index] = new ResourceDictionary { Source = target };
        }
        else
        {
            dictionaries.Insert(0, new ResourceDictionary { Source = target });
        }

        var accent = RgbColor.TryParse(settings.AccentHex, out var parsed) ? parsed : new RgbColor(124, 92, 252);
        var accentColor = Color.FromRgb(accent.R, accent.G, accent.B);

        // Text/selection accent: lifted in dark mode so it stays legible on dark layers.
        var textAccent = IsDark ? Lighten(accentColor, 0.28) : Lighten(accentColor, -0.05);
        var accentBrush = FrozenBrush(textAccent);
        var soft = FrozenBrush(Color.FromArgb(38, textAccent.R, textAccent.G, textAccent.B));
        var border = FrozenBrush(Color.FromArgb(96, textAccent.R, textAccent.G, textAccent.B));
        var hover = FrozenBrush(Lighten(textAccent, IsDark ? 0.08 : 0.10));
        var pressed = FrozenBrush(Lighten(textAccent, -0.15));

        // Button accent: darkened until a white label clears 4.5:1, keeping the brand hue.
        var button = accentColor;
        for (var i = 0; i < 12 && Contrast(Colors.White, button) < 4.5; i++)
        {
            button = Lighten(button, -0.08);
        }
        var buttonHover = FrozenBrush(Lighten(button, 0.08));
        var buttonPressed = FrozenBrush(Lighten(button, -0.10));

        application.Resources["AccentBrush"] = accentBrush;
        application.Resources["AccentSoftBrush"] = soft;
        application.Resources["AccentBorderBrush"] = border;
        application.Resources["AccentHoverBrush"] = hover;
        application.Resources["AccentPressedBrush"] = pressed;
        application.Resources["AccentColor"] = textAccent;
        application.Resources["AccentButtonBrush"] = FrozenBrush(button);
        application.Resources["AccentButtonHoverBrush"] = buttonHover;
        application.Resources["AccentButtonPressedBrush"] = buttonPressed;
        application.Resources["AccentForegroundBrush"] = Brushes.White;

        if (_window is not null) ApplyToWindow(_window);
    }

    public void AttachWindow(Window window)
    {
        _window = window;
        ApplyToWindow(window);
    }

    private void ApplyToWindow(Window window)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
        _micaActive = _settings.Current.UseMica && DwmHelper.TryEnableMica(hwnd, IsDark);
        DwmHelper.SetDarkTitleBar(hwnd, IsDark);

        if (_micaActive)
        {
            window.Background = Brushes.Transparent;
        }
        else if (Application.Current.TryFindResource("AppBackgroundBrush") is Brush solid)
        {
            window.Background = solid;
        }
    }

    public static Color Lighten(Color color, double amount)
    {
        byte Channel(byte value)
        {
            var target = amount >= 0 ? 255 : 0;
            return (byte)Math.Clamp(value + (target - value) * Math.Abs(amount), 0, 255);
        }
        return Color.FromRgb(Channel(color.R), Channel(color.G), Channel(color.B));
    }

    private static SolidColorBrush FrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>WCAG relative luminance, used to keep label contrast readable on the accent gradient.</summary>
    private static double RelativeLuminance(Color color)
    {
        static double Channel(byte value)
        {
            var s = value / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
    }

    private static double Contrast(Color a, Color b)
    {
        var la = RelativeLuminance(a);
        var lb = RelativeLuminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
}
