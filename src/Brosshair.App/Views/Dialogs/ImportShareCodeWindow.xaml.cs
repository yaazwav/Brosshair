using System.Windows;
using System.Windows.Input;
using Brosshair.App.Services;

namespace Brosshair.App.Views.Dialogs;

public partial class ImportShareCodeWindow : Window
{
    public ImportShareCodeWindow(string title)
    {
        InitializeComponent();
        TitleText.Text = title;
        Loaded += (_, _) => CodeInput.Focus();
    }

    public ShareCodeInput? Result { get; private set; }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        var code = CodeInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            ErrorText.Text = "Bir paylaşım kodu yapıştır.";
            ErrorText.Visibility = Visibility.Visible;
            CodeInput.Focus();
            return;
        }

        Result = new ShareCodeInput(code, FavoriteToggle.IsChecked == true);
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
