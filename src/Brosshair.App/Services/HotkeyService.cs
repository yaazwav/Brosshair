using System.Runtime.InteropServices;
using System.Windows.Interop;
using Brosshair.Core.Models;
using Brosshair.Core.Services;

namespace Brosshair.App.Services;

/// <summary>Registers global hotkeys on the main window and dispatches WM_HOTKEY.</summary>
public sealed class HotkeyService : IDisposable
{
    private const int ToggleId = 0xB001;
    private const int HideId = 0xB002;
    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;

    private readonly IAppLogger _logger;
    private HwndSource? _source;
    private IntPtr _hwnd;
    private HotkeySettings? _applied;

    public HotkeyService(IAppLogger logger) => _logger = logger;

    public event EventHandler? ToggleRequested;
    public event EventHandler? HideRequested;
    public event EventHandler? HotkeysChanged;

    public void Attach(IntPtr mainWindowHandle)
    {
        if (_hwnd != IntPtr.Zero) return;
        _hwnd = mainWindowHandle;
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(WndProc);
    }

    public HotkeySettings? Applied => _applied?.Clone();

    /// <summary>Atomically applies a new shortcut set. Invalid or unavailable shortcuts are rejected.</summary>
    public bool TryApply(HotkeySettings desired, out string? error)
    {
        error = null;
        if (_hwnd == IntPtr.Zero)
        {
            error = "Uygulama penceresi henüz hazır değil.";
            return false;
        }

        var normalized = new HotkeySettings
        {
            ToggleOverlay = desired.ToggleOverlay.Normalize(),
            HideOverlay = desired.HideOverlay.Normalize()
        };

        if (!HotkeyRules.TryValidate(normalized.ToggleOverlay, out error)) return false;
        if (!HotkeyRules.TryValidate(normalized.HideOverlay, out error)) return false;
        if (HotkeyRules.TryFindDuplicate(normalized.Entries(), out var duplicate))
        {
            error = duplicate;
            return false;
        }

        UnregisterAll();
        if (!Register(normalized.ToggleOverlay, ToggleId, "Katmanı aç / kapat", out error))
        {
            UnregisterAll();
            RestorePrevious();
            return false;
        }
        if (!Register(normalized.HideOverlay, HideId, "Katmanı göster / gizle", out error))
        {
            UnregisterAll();
            RestorePrevious();
            return false;
        }

        _applied = normalized;
        _logger.Info($"Global shortcuts active: {normalized.ToggleOverlay.Display()} / {normalized.HideOverlay.Display()}.");
        HotkeysChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void RestorePrevious()
    {
        if (_applied is null) return;
        if (Register(_applied.ToggleOverlay, ToggleId, "Katmanı aç / kapat", out _) &&
            Register(_applied.HideOverlay, HideId, "Katmanı göster / gizle", out _))
        {
            _logger.Warn("New shortcuts were rejected; previous shortcuts restored.");
        }
        else
        {
            _logger.Warn("Previous shortcuts could not be restored.");
        }
    }

    private bool Register(HotkeyDefinition hotkey, int id, string name, out string? error)
    {
        error = null;
        var virtualKey = HotkeyRules.ToVirtualKey(hotkey.Key);
        if (virtualKey == 0)
        {
            error = $"'{hotkey.Key}' kaydedilemiyor.";
            return false;
        }
        var modifiers = (uint)hotkey.Modifiers | ModNoRepeat;
        if (!RegisterHotKey(_hwnd, id, modifiers, (uint)virtualKey))
        {
            error = $"{hotkey.Display()} başka bir uygulama tarafından kullanılıyor ({name}).";
            return false;
        }
        return true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmHotkey) return IntPtr.Zero;
        var id = wParam.ToInt32();
        if (id == ToggleId)
        {
            handled = true;
            ToggleRequested?.Invoke(this, EventArgs.Empty);
        }
        else if (id == HideId)
        {
            handled = true;
            HideRequested?.Invoke(this, EventArgs.Empty);
        }
        return IntPtr.Zero;
    }

    private void UnregisterAll()
    {
        if (_hwnd == IntPtr.Zero) return;
        UnregisterHotKey(_hwnd, ToggleId);
        UnregisterHotKey(_hwnd, HideId);
    }

    public void Dispose()
    {
        UnregisterAll();
        _source?.RemoveHook(WndProc);
        _source = null;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
