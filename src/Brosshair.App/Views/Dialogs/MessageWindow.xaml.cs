using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Brosshair.App.Views.Dialogs;

public partial class MessageWindow : Window
{
    public MessageWindow(string title, string message, string primaryText, string? secondaryText, bool danger)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;

        if (secondaryText is not null)
        {
            var secondary = new Button
            {
                Content = secondaryText,
                Style = (Style)FindResource("SecondaryButtonStyle"),
                Margin = new Thickness(0, 0, 10, 0)
            };
            secondary.Click += (_, _) => DialogResult = false;
            ButtonPanel.Children.Add(secondary);
        }

        var primary = new Button
        {
            Content = primaryText,
            Style = (Style)FindResource(danger ? "DangerButtonStyle" : "PrimaryButtonStyle"),
            IsDefault = true
        };
        primary.Click += (_, _) => DialogResult = true;
        ButtonPanel.Children.Add(primary);

        if (secondaryText is null) CancelButtonFallback();
        Loaded += (_, _) => primary.Focus();
    }

    private void CancelButtonFallback()
    {
        // ESC closes informational dialogs.
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) DialogResult = false;
        };
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
