using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Brosshair.Core.Models;

namespace Brosshair.App.Controls;

public partial class HotkeyBox : UserControl
{
    public static readonly DependencyProperty HotkeyProperty = DependencyProperty.Register(
        nameof(Hotkey),
        typeof(HotkeyDefinition),
        typeof(HotkeyBox),
        new FrameworkPropertyMetadata(HotkeyDefinition.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnHotkeyChanged));

    private bool _capturing;

    public HotkeyBox()
    {
        InitializeComponent();
        UpdateDisplay();
    }

    public HotkeyDefinition Hotkey
    {
        get => (HotkeyDefinition)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    private static void OnHotkeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is HotkeyBox box && !box._capturing) box.UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        var hotkey = Hotkey;
        DisplayText.Text = hotkey is null || hotkey.IsEmpty ? "Atanmadı" : hotkey.Display();
        DisplayText.Foreground = (System.Windows.Media.Brush)FindResource(hotkey is null || hotkey.IsEmpty ? "TextTertiaryBrush" : "TextPrimaryBrush");
        HintText.Visibility = Visibility.Visible;
    }

    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        Focus();
        Keyboard.Focus(this);
        _capturing = true;
        HintText.Visibility = Visibility.Collapsed;
        DisplayText.Text = "Bir kısayola bas…";
        DisplayText.Foreground = (System.Windows.Media.Brush)FindResource("AccentBrush");
        e.Handled = true;
    }

    private void Root_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_capturing) return;
        e.Handled = true;

        if (e.Key == Key.Escape)
        {
            EndCapture();
            return;
        }

        if (e.Key is Key.Back or Key.Delete)
        {
            SetCurrentValue(HotkeyProperty, HotkeyDefinition.Empty);
            EndCapture();
            return;
        }

        if (IsModifierKey(e.Key))
        {
            DisplayText.Text = $"{DescribeModifiers()}+ …";
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var virtualKey = KeyInterop.VirtualKeyFromKey(key);
        var keyName = HotkeyRules.FromVirtualKey(virtualKey);
        if (keyName is null)
        {
            DisplayText.Text = "Desteklenmeyen tuş — başka bir tane dene";
            return;
        }

        var hotkey = new HotkeyDefinition(ReadModifiers(), keyName);
        SetCurrentValue(HotkeyProperty, hotkey);
        EndCapture();
    }

    private void Root_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_capturing) EndCapture();
    }

    private void EndCapture()
    {
        _capturing = false;
        UpdateDisplay();
    }

    private static bool IsModifierKey(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    private static HotkeyModifiers ReadModifiers()
    {
        var modifiers = HotkeyModifiers.None;
        var current = Keyboard.Modifiers;
        if ((current & ModifierKeys.Control) != 0) modifiers |= HotkeyModifiers.Control;
        if ((current & ModifierKeys.Alt) != 0) modifiers |= HotkeyModifiers.Alt;
        if ((current & ModifierKeys.Shift) != 0) modifiers |= HotkeyModifiers.Shift;
        if ((current & ModifierKeys.Windows) != 0) modifiers |= HotkeyModifiers.Win;
        return modifiers;
    }

    private static string DescribeModifiers()
    {
        var modifiers = ReadModifiers();
        var parts = new List<string>();
        if (modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        return string.Join(" + ", parts);
    }
}
