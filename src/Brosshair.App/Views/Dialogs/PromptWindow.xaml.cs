using System.Windows;
using System.Windows.Input;

namespace Brosshair.App.Views.Dialogs;

public partial class PromptWindow : Window
{
    public PromptWindow(string title, string label, string? initialValue, string? placeholder)
    {
        InitializeComponent();
        TitleText.Text = title;
        LabelText.Text = label;
        Input.Text = initialValue ?? string.Empty;
        Loaded += (_, _) =>
        {
            Input.Focus();
            Input.SelectAll();
        };
    }

    public string? Result { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var value = Input.Text.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            ErrorText.Text = "Bir değer gerekli.";
            ErrorText.Visibility = Visibility.Visible;
            Input.Focus();
            return;
        }
        Result = value;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) DialogResult = false;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
