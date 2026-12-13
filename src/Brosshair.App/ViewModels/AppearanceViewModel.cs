using System.Windows.Input;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Models;

namespace Brosshair.App.ViewModels;

public sealed class AppearanceViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private string _accentHexInput;
    private string _accentError = string.Empty;

    public AppearanceViewModel(SettingsService settings)
    {
        _settings = settings;
        _accentHexInput = settings.Current.AccentHex;

        SetThemeCommand = new RelayCommand(parameter =>
        {
            if (parameter is string value && Enum.TryParse<ThemeMode>(value, ignoreCase: true, out var mode))
                SetTheme(mode);
        });
        SelectAccentCommand = new RelayCommand(parameter =>
        {
            if (parameter is string hex && RgbColor.TryParse(hex, out var color))
                ApplyAccent(color);
        });
        ApplyCustomAccentCommand = new RelayCommand(() =>
        {
            if (RgbColor.TryParse(_accentHexInput, out var color)) ApplyAccent(color);
            else AccentError = "#7C5CFC gibi geçerli bir renk gir.";
        });

        _settings.GeneralChanged += (_, _) => RefreshFromSettings();
    }

    public IReadOnlyList<ColorSwatch> AccentSwatches { get; } = new[]
    {
        new ColorSwatch("#7C5CFC", "Brosshair moru"),
        new ColorSwatch("#0078D4", "Windows mavisi"),
        new ColorSwatch("#00B294", "Turkuaz"),
        new ColorSwatch("#0F7B0F", "Yeşil"),
        new ColorSwatch("#FF8C00", "Turuncu"),
        new ColorSwatch("#E3008C", "Macenta"),
        new ColorSwatch("#C239B3", "Mor"),
        new ColorSwatch("#E81123", "Kırmızı")
    };

    public bool IsLightTheme => _settings.Current.Theme == ThemeMode.Light;
    public bool IsDarkTheme => _settings.Current.Theme == ThemeMode.Dark;
    public bool IsSystemTheme => _settings.Current.Theme == ThemeMode.System;
    public string ThemeSummary => _settings.Current.Theme switch
    {
        ThemeMode.Light => "Açık tema etkin.",
        ThemeMode.Dark => "Koyu tema etkin.",
        _ => "Windows uygulama teması takip ediliyor."
    };

    public string AccentHexInput
    {
        get => _accentHexInput;
        set
        {
            if (SetProperty(ref _accentHexInput, value)) AccentError = string.Empty;
        }
    }

    public string AccentError
    {
        get => _accentError;
        private set
        {
            if (SetProperty(ref _accentError, value)) OnPropertyChanged(nameof(HasAccentError));
        }
    }

    public bool HasAccentError => !string.IsNullOrWhiteSpace(AccentError);
    public string CurrentAccentHex => _settings.Current.AccentHex;

    public bool UseMica
    {
        get => _settings.Current.UseMica;
        set
        {
            if (_settings.Current.UseMica == value) return;
            _settings.Update(settings => settings.UseMica = value);
            OnPropertyChanged();
        }
    }

    public bool ReducedMotion
    {
        get => _settings.Current.ReducedMotion;
        set
        {
            if (_settings.Current.ReducedMotion == value) return;
            _settings.Update(settings => settings.ReducedMotion = value);
            OnPropertyChanged();
        }
    }

    public ICommand SetThemeCommand { get; }
    public ICommand SelectAccentCommand { get; }
    public ICommand ApplyCustomAccentCommand { get; }

    private void SetTheme(ThemeMode mode)
    {
        if (_settings.Current.Theme == mode) return;
        _settings.Update(settings => settings.Theme = mode);
        OnAllPropertiesChanged();
    }

    private void ApplyAccent(RgbColor color)
    {
        AccentError = string.Empty;
        _accentHexInput = color.ToHex();
        OnPropertyChanged(nameof(AccentHexInput));
        _settings.Update(settings => settings.AccentHex = color.ToHex());
        OnPropertyChanged(nameof(CurrentAccentHex));
    }

    private void RefreshFromSettings()
    {
        _accentHexInput = _settings.Current.AccentHex;
        OnAllPropertiesChanged();
    }
}
