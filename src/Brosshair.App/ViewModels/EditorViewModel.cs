using System.Windows.Input;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure.Repositories;

namespace Brosshair.App.ViewModels;

/// <summary>
/// Professional crosshair editor. Every edit is pushed to a working copy, previewed immediately
/// through the shared renderer, applied live to the overlay, and recorded for undo/redo.
/// </summary>
public sealed class EditorViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly PresetRepository _presets;
    private readonly IDialogService _dialogs;
    private readonly IAppLogger _logger;
    private readonly Stack<CrosshairStyle> _undo = new();
    private readonly Stack<CrosshairStyle> _redo = new();
    private CrosshairStyle _style;
    private CrosshairStyle _previewStyle;
    private bool _publishing;
    private bool _hasUnsavedChanges;
    private string _statusMessage = "Canlı önizleme açık. Değişiklikler katmana anında uygulanır.";
    private string _colorError = string.Empty;

    public EditorViewModel(
        SettingsService settings,
        PresetRepository presets,
        IDialogService dialogs,
        IAppLogger logger)
    {
        _settings = settings;
        _presets = presets;
        _dialogs = dialogs;
        _logger = logger;
        _style = settings.Current.Style.Clone();
        _previewStyle = _style.Clone();

        UndoCommand = new RelayCommand(Undo, () => _undo.Count > 0);
        RedoCommand = new RelayCommand(Redo, () => _redo.Count > 0);
        SavePresetCommand = new AsyncRelayCommand(SavePresetAsync);
        ResetCommand = new AsyncRelayCommand(ResetAsync);
        ApplyCommand = new RelayCommand(() =>
        {
            Publish();
            StatusMessage = "Geçerli nişangah katmanda etkin.";
        });
        ApplyShapeCommand = new RelayCommand(parameter =>
        {
            if (parameter is string shape && Enum.TryParse<CrosshairShape>(shape, ignoreCase: true, out var parsed))
                ApplyShape(parsed);
        });
        SetSwatchCommand = new RelayCommand(parameter =>
        {
            if (parameter is string hex && RgbColor.TryParse(hex, out var color))
                Edit(style => style.Color = color);
        });
        UseOutlineSwatchCommand = new RelayCommand(parameter =>
        {
            if (parameter is string hex && RgbColor.TryParse(hex, out var color))
                Edit(style => style.OutlineColor = color);
        });

        _settings.StyleChanged += OnExternalStyleChanged;
    }

    public IReadOnlyList<ColorSwatch> Swatches { get; } = new[]
    {
        new ColorSwatch("#FFFFFF", "Beyaz"),
        new ColorSwatch("#3DFF8B", "Yeşil"),
        new ColorSwatch("#4DE8FF", "Camgöbeği"),
        new ColorSwatch("#FFC24D", "Amber"),
        new ColorSwatch("#FF4D5E", "Kırmızı"),
        new ColorSwatch("#FF4DDB", "Pembe"),
        new ColorSwatch("#B07CFF", "Mor"),
        new ColorSwatch("#7CE7FF", "Buz")
    };

    public CrosshairStyle PreviewStyle => _previewStyle;
    public string ActivePresetName => _settings.Current.ActivePresetName ?? "Özel nişangah";
    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        private set
        {
            if (SetProperty(ref _hasUnsavedChanges, value))
                OnPropertyChanged(nameof(UnsavedLabel));
        }
    }

    public string UnsavedLabel => HasUnsavedChanges ? "Kaydedilmemiş değişiklikler" : "Tüm değişiklikler ayarlara kaydedildi";

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ColorError
    {
        get => _colorError;
        private set
        {
            if (SetProperty(ref _colorError, value)) OnPropertyChanged(nameof(HasColorError));
        }
    }

    public bool HasColorError => !string.IsNullOrWhiteSpace(ColorError);

    // Geometry toggles
    public bool ShowLeft
    {
        get => _style.ShowLeft;
        set => Edit(style => style.ShowLeft = value);
    }
    public bool ShowRight
    {
        get => _style.ShowRight;
        set => Edit(style => style.ShowRight = value);
    }
    public bool ShowTop
    {
        get => _style.ShowTop;
        set => Edit(style => style.ShowTop = value);
    }
    public bool ShowBottom
    {
        get => _style.ShowBottom;
        set => Edit(style => style.ShowBottom = value);
    }
    public bool ShowCenterDot
    {
        get => _style.ShowCenterDot;
        set => Edit(style => style.ShowCenterDot = value);
    }
    public bool ShowCircle
    {
        get => _style.ShowCircle;
        set => Edit(style => style.ShowCircle = value);
    }
    public bool ShowSquare
    {
        get => _style.ShowSquare;
        set => Edit(style => style.ShowSquare = value);
    }
    public bool ShowOutline
    {
        get => _style.ShowOutline;
        set => Edit(style => style.ShowOutline = value);
    }

    // Geometry values
    public double Length
    {
        get => _style.Length;
        set => Edit(style => style.Length = value);
    }
    public double Thickness
    {
        get => _style.Thickness;
        set => Edit(style => style.Thickness = value);
    }
    public double Gap
    {
        get => _style.Gap;
        set => Edit(style => style.Gap = value);
    }
    public double Rotation
    {
        get => _style.Rotation;
        set => Edit(style => style.Rotation = value);
    }
    public double Opacity
    {
        get => _style.Opacity;
        set => Edit(style => style.Opacity = value);
    }
    public int OpacityPercent
    {
        get => (int)Math.Round(_style.Opacity * 100);
        set => Edit(style => style.Opacity = Math.Clamp(value, 5, 100) / 100.0);
    }
    public double DotSize
    {
        get => _style.DotSize;
        set => Edit(style => style.DotSize = value);
    }
    public double CircleDiameter
    {
        get => _style.CircleDiameter;
        set => Edit(style => style.CircleDiameter = value);
    }
    public double CircleThickness
    {
        get => _style.CircleThickness;
        set => Edit(style => style.CircleThickness = value);
    }
    public double SquareSize
    {
        get => _style.SquareSize;
        set => Edit(style => style.SquareSize = value);
    }
    public double SquareThickness
    {
        get => _style.SquareThickness;
        set => Edit(style => style.SquareThickness = value);
    }
    public double OutlineThickness
    {
        get => _style.OutlineThickness;
        set => Edit(style => style.OutlineThickness = value);
    }
    public double OffsetX
    {
        get => _style.OffsetX;
        set => Edit(style => style.OffsetX = value);
    }
    public double OffsetY
    {
        get => _style.OffsetY;
        set => Edit(style => style.OffsetY = value);
    }

    // Colors
    public string HexColor
    {
        get => _style.Color.ToHex();
        set
        {
            if (string.Equals(value, HexColor, StringComparison.OrdinalIgnoreCase)) return;
            if (!RgbColor.TryParse(value, out var color))
            {
                ColorError = "#RRGGBB, #RGB veya rgb(r, g, b) biçimini kullan.";
                return;
            }
            ColorError = string.Empty;
            Edit(style => style.Color = color);
        }
    }

    public int ColorR
    {
        get => _style.Color.R;
        set => Edit(style => style.Color = new RgbColor((byte)Math.Clamp(value, 0, 255), style.Color.G, style.Color.B));
    }
    public int ColorG
    {
        get => _style.Color.G;
        set => Edit(style => style.Color = new RgbColor(style.Color.R, (byte)Math.Clamp(value, 0, 255), style.Color.B));
    }
    public int ColorB
    {
        get => _style.Color.B;
        set => Edit(style => style.Color = new RgbColor(style.Color.R, style.Color.G, (byte)Math.Clamp(value, 0, 255)));
    }

    public string OutlineHex
    {
        get => _style.OutlineColor.ToHex();
        set
        {
            if (string.Equals(value, OutlineHex, StringComparison.OrdinalIgnoreCase)) return;
            if (!RgbColor.TryParse(value, out var color))
            {
                ColorError = "Dış çizgi rengi geçerli bir HEX veya rgb() değeri olmalı.";
                return;
            }
            ColorError = string.Empty;
            Edit(style => style.OutlineColor = color);
        }
    }

    public ICommand UndoCommand { get; }
    public ICommand RedoCommand { get; }
    public ICommand SavePresetCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand ApplyShapeCommand { get; }
    public ICommand SetSwatchCommand { get; }
    public ICommand UseOutlineSwatchCommand { get; }

    private void Edit(Action<CrosshairStyle> mutate)
    {
        var before = _style.Clone();
        mutate(_style);
        _style.ClampInPlace();
        if (string.Equals(before.Signature(), _style.Signature(), StringComparison.Ordinal)) return;

        PushUndo(before);
        AfterChange();
    }

    private void AfterChange()
    {
        _redo.Clear();
        _previewStyle = _style.Clone();
        HasUnsavedChanges = true;
        OnAllPropertiesChanged();
        UpdateCommandStates();
        Publish();
    }

    private void Publish()
    {
        _publishing = true;
        try
        {
            _settings.ApplyStyle(_style, null, null, fromEditor: true);
        }
        finally
        {
            _publishing = false;
        }
        OnPropertyChanged(nameof(ActivePresetName));
    }

    private void PushUndo(CrosshairStyle before)
    {
        _undo.Push(before);
        if (_undo.Count > 100)
        {
            var trimmed = _undo.Reverse().Skip(1).Reverse().ToList();
            _undo.Clear();
            foreach (var item in trimmed) _undo.Push(item);
        }
    }

    private void Undo()
    {
        if (_undo.Count == 0) return;
        _redo.Push(_style.Clone());
        _style = _undo.Pop();
        _previewStyle = _style.Clone();
        OnAllPropertiesChanged();
        UpdateCommandStates();
        Publish();
        StatusMessage = "Son değişiklik geri alındı.";
    }

    private void Redo()
    {
        if (_redo.Count == 0) return;
        _undo.Push(_style.Clone());
        _style = _redo.Pop();
        _previewStyle = _style.Clone();
        OnAllPropertiesChanged();
        UpdateCommandStates();
        Publish();
        StatusMessage = "Değişiklik yinelendi.";
    }

    private void ApplyShape(CrosshairShape shape)
    {
        var next = CrosshairStyle.CreateDefault();
        next.Color = _style.Color;
        next.OutlineColor = _style.OutlineColor;
        next.Opacity = _style.Opacity;
        next.Thickness = Math.Clamp(_style.Thickness, 1, 6);
        next.ShowOutline = _style.ShowOutline;
        next.OutlineThickness = _style.OutlineThickness;

        switch (shape)
        {
            case CrosshairShape.Classic:
                next.ShowLeft = next.ShowRight = next.ShowTop = next.ShowBottom = true;
                next.Length = 10;
                next.Gap = 6;
                break;
            case CrosshairShape.Dot:
                next.ShowLeft = next.ShowRight = next.ShowTop = next.ShowBottom = false;
                next.ShowCenterDot = true;
                next.DotSize = Math.Max(2, _style.DotSize);
                break;
            case CrosshairShape.Circle:
                next.ShowLeft = next.ShowRight = next.ShowTop = next.ShowBottom = false;
                next.ShowCircle = true;
                next.CircleDiameter = Math.Max(16, _style.CircleDiameter);
                break;
            case CrosshairShape.TShape:
                next.ShowLeft = next.ShowRight = next.ShowBottom = true;
                next.ShowTop = false;
                next.Length = 10;
                next.Gap = 4;
                break;
            case CrosshairShape.Cross:
                next.ShowLeft = next.ShowRight = next.ShowTop = next.ShowBottom = true;
                next.Length = 14;
                next.Gap = 0;
                next.Thickness = Math.Max(1, _style.Thickness);
                break;
            case CrosshairShape.Square:
                next.ShowLeft = next.ShowRight = next.ShowTop = next.ShowBottom = false;
                next.ShowSquare = true;
                next.SquareSize = Math.Max(14, _style.SquareSize);
                break;
            default:
                break;
        }

        ReplaceStyle(next, "Şekil şablonu uygulandı.");
    }

    private void ReplaceStyle(CrosshairStyle next, string status)
    {
        var before = _style.Clone();
        next.ClampInPlace();
        if (string.Equals(before.Signature(), next.Signature(), StringComparison.Ordinal)) return;
        PushUndo(before);
        _style = next;
        AfterChange();
        StatusMessage = status;
    }

    private async Task SavePresetAsync()
    {
        var suggested = _settings.Current.ActivePresetName is { Length: > 0 } name ? $"{name} kopyası" : "Nişangahım";
        var presetName = await _dialogs.PromptAsync("Nişangah hazır ayarını kaydet", "Hazır ayar adı", suggested, "Bu nişangaha bir ad ver");
        if (presetName is null) return;

        var preset = new Preset
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = presetName,
            Category = PresetCategories.Custom,
            Description = "Nişangah düzenleyicisinden kaydedildi.",
            Style = _style.Clone()
        };

        try
        {
            var stored = await _presets.SaveCustomAsync(preset);
            _publishing = true;
            try
            {
                _settings.ApplyStyle(_style, stored.Id, stored.Name, fromEditor: false);
            }
            finally
            {
                _publishing = false;
            }
            HasUnsavedChanges = false;
            OnPropertyChanged(nameof(ActivePresetName));
            StatusMessage = $"'{stored.Name}' kitaplığa kaydedildi.";
        }
        catch (Exception ex)
        {
            _logger.Error("Saving a preset failed.", ex);
            await _dialogs.ShowAsync("Hazır ayar kaydedilemedi", ex.Message);
        }
    }

    private async Task ResetAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Nişangahı sıfırla",
            "Her görsel özellik varsayılan klasik nişangaha sıfırlansın mı? Kayıtlı hazır ayarların etkilenmez ve bu işlemi geri alabilirsin.",
            "Sıfırla");
        if (confirmed) ReplaceStyle(CrosshairStyle.CreateDefault(), "Nişangah varsayılanlara sıfırlandı.");
    }

    private void OnExternalStyleChanged(object? sender, EventArgs e)
    {
        if (_publishing) return;
        _style = _settings.Current.Style.Clone();
        _previewStyle = _style.Clone();
        _undo.Clear();
        _redo.Clear();
        HasUnsavedChanges = false;
        OnAllPropertiesChanged();
        UpdateCommandStates();
    }

    private void UpdateCommandStates()
    {
        (UndoCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RedoCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
