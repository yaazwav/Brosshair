using Brosshair.Core.Services;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using System.Diagnostics;

namespace Brosshair.App.Services;

/// <summary>
/// Tray icon built on WinForms NotifyIcon. All WinForms types are aliased to avoid ambiguity
/// with WPF types (Application, MenuItem, etc.).
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly IAppLogger _logger;
    private Forms.NotifyIcon? _notifyIcon;
    private Drawing.Icon? _icon;
    private bool _overlayEnabled = true;
    private bool _overlayHidden;

    public TrayService(IAppLogger logger) => _logger = logger;

    public event EventHandler? ShowRequested;
    public event EventHandler? ToggleOverlayRequested;
    public event EventHandler? ToggleHiddenRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? ExitRequested;

    public bool IsVisible => _notifyIcon?.Visible == true;

    public void Initialize(bool visible)
    {
        if (_notifyIcon is not null) return;

        _icon = LoadIcon();
        var menu = new Forms.ContextMenuStrip();
        menu.Opening += (_, _) => RebuildMenu(menu);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = "Brosshair",
            Visible = visible,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => ShowRequested?.Invoke(this, EventArgs.Empty);
        _logger.Info("Tray icon initialized.");
    }

    private static Drawing.Icon LoadIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(path))
            {
                var extracted = Drawing.Icon.ExtractAssociatedIcon(path);
                if (extracted is not null) return extracted;
            }
        }
        catch
        {
            // Fall back to the stock icon.
        }
        return Drawing.SystemIcons.Application;
    }

    private void RebuildMenu(Forms.ContextMenuStrip menu)
    {
        menu.Items.Clear();

        var open = new Forms.ToolStripMenuItem("Brosshair'i aç", null, (_, _) => ShowRequested?.Invoke(this, EventArgs.Empty))
        {
            Font = new Drawing.Font(Forms.Control.DefaultFont, Drawing.FontStyle.Bold)
        };
        menu.Items.Add(open);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem(
            _overlayEnabled ? "Katmanı kapat" : "Katmanı aç",
            null,
            (_, _) => ToggleOverlayRequested?.Invoke(this, EventArgs.Empty)));
        menu.Items.Add(new Forms.ToolStripMenuItem(
            _overlayHidden ? "Katmanı göster" : "Katmanı gizle",
            null,
            (_, _) => ToggleHiddenRequested?.Invoke(this, EventArgs.Empty))
        {
            Enabled = _overlayEnabled
        });
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Ayarlar", null, (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Brosshair'den çık", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty)));
    }

    public void UpdateState(bool overlayEnabled, bool overlayHidden)
    {
        _overlayEnabled = overlayEnabled;
        _overlayHidden = overlayHidden;
        if (_notifyIcon is null) return;
        _notifyIcon.Text = overlayEnabled
            ? (overlayHidden ? "Brosshair — katman gizli" : "Brosshair — katman etkin")
            : "Brosshair — katman kapalı";
        if (_notifyIcon.Text.Length > 63) _notifyIcon.Text = _notifyIcon.Text[..63];
    }

    public void SetVisible(bool visible)
    {
        if (_notifyIcon is null) return;
        _notifyIcon.Visible = visible;
    }

    public void ShowBalloon(string title, string message)
    {
        if (_notifyIcon?.Visible != true) return;
        try
        {
            _notifyIcon.BalloonTipTitle = title;
            _notifyIcon.BalloonTipText = message;
            _notifyIcon.ShowBalloonTip(3500);
        }
        catch
        {
            // Balloons are optional.
        }
    }

    public void Dispose()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }
        _icon?.Dispose();
        _icon = null;
    }
}
