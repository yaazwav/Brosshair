using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WinForms = System.Windows.Forms;

namespace Brosshair.Installer;

public partial class InstallerWindow : Window
{
    private readonly InstallerMode _mode;
    private readonly InstallOptions _options;
    private InstalledVersion? _existing;
    private bool _busy;
    private bool _launched;

    public InstallerWindow(InstallerMode mode, InstallOptions options)
    {
        InitializeComponent();
        _mode = mode;
        _options = options;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        PlayEntrance();

        if (_mode == InstallerMode.Install)
        {
            _existing = InstallEngine.DetectExisting();
            if (_existing is not null)
            {
                _options.InstallDirectory = _existing.Location;
                OptionsTitle.Text = "Brosshair'i güncelle";
                OptionsSubtitle.Text =
                    $"Bilgisayarında Brosshair {_existing.Version} kurulu. Yeni sürüm aynı klasöre güvenle kurulacak; " +
                    "ayarların ve hazır ayarların korunur.";
                UpdateNotice.Visibility = Visibility.Visible;
                UpdateNoticeText.Text = $"Mevcut sürüm v{_existing.Version} → v{ProductInfo.Version}";
                PrimaryActionButton.Content = "Güncelle";
                PathBox.IsEnabled = false;
                BrowseButton.IsEnabled = false;
            }

            PathBox.Text = _options.InstallDirectory;
            DesktopShortcutCheck.IsChecked = _options.DesktopShortcut;
            StartMenuShortcutCheck.IsChecked = _options.StartMenuShortcut;
            LaunchCheck.IsChecked = _options.LaunchAfterInstall;
            PrimaryActionButton.Focus();
        }
        else
        {
            ModeBadgeText.Text = "KALDIRMA";
            OptionsTitle.Text = "Brosshair'i kaldır";
            OptionsSubtitle.Text =
                "Brosshair bu bilgisayardan kaldırılacak. Masaüstü ve başlat menüsü kısayolları ile " +
                "Windows kayıtları da temizlenir.";
            PathBox.Text = _options.InstallDirectory;
            PathBox.IsEnabled = false;
            BrowseButton.Visibility = Visibility.Collapsed;
            OptionsSection.Visibility = Visibility.Collapsed;
            RemoveDataSection.Visibility = Visibility.Visible;
            PrimaryActionButton.Content = "Kaldır";
            PrimaryActionButton.Style = (Style)FindResource("DangerButtonStyle");
            PrimaryActionButton.Focus();
        }
    }

    private async void PrimaryAction_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;

        if (_mode == InstallerMode.Install)
        {
            var path = (PathBox.Text ?? string.Empty).Trim();
            if (!ValidateInstallDirectory(path, out var error))
            {
                ShowError(error);
                return;
            }

            _options.InstallDirectory = path;
            _options.DesktopShortcut = DesktopShortcutCheck.IsChecked == true;
            _options.StartMenuShortcut = StartMenuShortcutCheck.IsChecked == true;
            _options.LaunchAfterInstall = LaunchCheck.IsChecked == true;

            BeginProgress(false);
            try
            {
                await InstallEngine.InstallAsync(_options, CreateProgress());
                if (_options.LaunchAfterInstall)
                {
                    InstallEngine.LaunchInstalledApp(_options.InstallDirectory);
                    _launched = true;
                }

                ShowDone(true);
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }
        else
        {
            _options.RemoveUserData = RemoveDataCheck.IsChecked == true;
            BeginProgress(true);
            try
            {
                await InstallEngine.UninstallAsync(_options, CreateProgress());
                ShowDone(true);
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
            }
        }
    }

    private IProgress<InstallProgress> CreateProgress() => new Progress<InstallProgress>(UpdateProgress);

    private void BeginProgress(bool uninstalling)
    {
        _busy = true;
        ErrorText.Visibility = Visibility.Collapsed;
        ProgressTitle.Text = uninstalling ? "Kaldırılıyor…" : "Kuruluyor…";
        ProgressStatus.Text = "Hazırlanıyor…";
        PercentText.Text = "0%";
        ProgressFill.BeginAnimation(WidthProperty, null);
        ProgressFill.Width = 0;
        ShowPanel(ProgressPanel);
        StartAnimations();
    }

    private void UpdateProgress(InstallProgress progress)
    {
        PercentText.Text = $"{progress.Percent:0}%";
        ProgressStatus.Text = progress.Status;

        var trackWidth = ProgressTrack.ActualWidth > 1 ? ProgressTrack.ActualWidth : 440;
        var target = Math.Max(0, Math.Min(1, progress.Percent / 100.0)) * trackWidth;
        ProgressFill.BeginAnimation(WidthProperty,
            new DoubleAnimation(target, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
    }

    private void ShowDone(bool success)
    {
        _busy = false;
        StopAnimations();

        if (!success)
        {
            DoneTitle.Text = "İşlem tamamlanamadı";
            DoneMessage.Text = "Kurulum yarıda kaldı. Ayrıntılar için tekrar dene veya günlüğe bak.";
            DoneOpenButton.Visibility = Visibility.Collapsed;
            DonePrimaryButton.Content = "Kapat";
        }
        else if (_mode == InstallerMode.Install)
        {
            DoneTitle.Text = _existing is null ? "Brosshair kuruldu" : "Brosshair güncellendi";
            DoneMessage.Text = $"Brosshair {ProductInfo.Version} şuraya kuruldu: {_options.InstallDirectory}";
            DoneOpenButton.Visibility = _launched ? Visibility.Collapsed : Visibility.Visible;
            DonePrimaryButton.Content = "Bitir";
        }
        else
        {
            DoneTitle.Text = "Brosshair kaldırıldı";
            DoneMessage.Text = _options.RemoveUserData
                ? "Uygulama ve kullanıcı verileri silindi."
                : "Uygulama kaldırıldı; ayarların %APPDATA%\\Brosshair altında korundu.";
            if (_options.PendingReboot)
                DoneMessage.Text += " Kalan dosyalar yeniden başlatmada silinecek.";
            else if (_options.LeftoverFiles)
                DoneMessage.Text += string.IsNullOrEmpty(_options.LeftoverPath)
                    ? $" Kalan dosyalar {_options.InstallDirectory} klasöründe bırakıldı."
                    : $" Çalışan kaldırma aracı silinemedi: {_options.LeftoverPath} Yeniden başlatıp bu dosyayı silebilirsin.";
            DoneOpenButton.Visibility = Visibility.Collapsed;
            DonePrimaryButton.Content = "Bitir";
        }

        ShowPanel(DonePanel);
    }

    private void ShowFailure(Exception exception)
    {
        _busy = false;
        StopAnimations();
        ShowPanel(OptionsPanel);
        ShowError(exception.Message);
        PrimaryActionButton.IsEnabled = true;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void ShowPanel(FrameworkElement panel)
    {
        foreach (var candidate in new FrameworkElement[] { OptionsPanel, ProgressPanel, DonePanel })
            candidate.Visibility = ReferenceEquals(candidate, panel) ? Visibility.Visible : Visibility.Collapsed;

        panel.Opacity = 0;
        var translate = new TranslateTransform(0, 12);
        panel.RenderTransform = translate;
        panel.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        translate.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
    }

    private void StartAnimations()
    {
        SpinnerTransform.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
        ShimmerTransform.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(-120, 340, TimeSpan.FromSeconds(1.8))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            });
    }

    private void StopAnimations()
    {
        SpinnerTransform.BeginAnimation(RotateTransform.AngleProperty, null);
        ShimmerTransform.BeginAnimation(TranslateTransform.XProperty, null);
    }

    private void PlayEntrance()
    {
        Chrome.Opacity = 0;
        var scale = new ScaleTransform(0.985, 0.985, Width / 2, Height / 2);
        Chrome.RenderTransform = scale;
        Chrome.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)));
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.985, 1, TimeSpan.FromMilliseconds(280)) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.985, 1, TimeSpan.FromMilliseconds(280)) { EasingFunction = ease });
    }

    private static bool ValidateInstallDirectory(string path, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            error = "Bir kurulum klasörü seç.";
            return false;
        }

        try
        {
            path = Path.GetFullPath(path);
        }
        catch
        {
            error = "Kurulum klasörü geçerli değil.";
            return false;
        }

        if (path.Length > 220)
        {
            error = "Kurulum klasörü yolu çok uzun.";
            return false;
        }

        try
        {
            Directory.CreateDirectory(path);
            var probe = Path.Combine(path, ".brosshair-write-test");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
        }
        catch (Exception ex)
        {
            error = "Bu klasöre yazılamıyor: " + ex.Message;
            return false;
        }

        return true;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new WinForms.FolderBrowserDialog
        {
            Description = "Brosshair kurulum klasörünü seç",
            SelectedPath = PathBox.Text,
            ShowNewFolderButton = true
        };
        if (dialog.ShowDialog() == WinForms.DialogResult.OK)
            PathBox.Text = dialog.SelectedPath;
    }

    private void DoneOpen_Click(object sender, RoutedEventArgs e)
    {
        InstallEngine.LaunchInstalledApp(_options.InstallDirectory);
        _launched = true;
        DoneOpenButton.Visibility = Visibility.Collapsed;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        Close();
    }
}
