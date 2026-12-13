using System.Windows;
using System.Windows.Input;

namespace Brosshair.App.Views.Dialogs;

public partial class ShareCodeWindow : Window
{
    public ShareCodeWindow(string title, string presetName, string code)
    {
        InitializeComponent();
        TitleText.Text = title;
        DescriptionText.Text = $"'{presetName}' için paylaşım kodu. Kodu kopyalayıp Brosshair kullanan birine gönderebilirsin.";
        CodeBox.Text = code;
        Loaded += (_, _) =>
        {
            CodeBox.Focus();
            CodeBox.SelectAll();
        };
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(CodeBox.Text);
            CopyStatusText.Text = "Kod panoya kopyalandı.";
            CopyStatusText.Visibility = Visibility.Visible;
            CopyButton.Content = "Kopyalandı";
        }
        catch (Exception ex)
        {
            CopyStatusText.Foreground = (System.Windows.Media.Brush)FindResource("DangerTextBrush");
            CopyStatusText.Text = $"Kod kopyalanamadı: {ex.Message}";
            CopyStatusText.Visibility = Visibility.Visible;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
