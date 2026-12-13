using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using Brosshair.App.Interop;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Services;
using Brosshair.Infrastructure;

namespace Brosshair.App.ViewModels;

public sealed class AboutViewModel : ObservableObject
{
    private readonly AppPaths _paths;
    private readonly IDialogService _dialogs;

    public AboutViewModel(AppPaths paths, IDialogService dialogs)
    {
        _paths = paths;
        _dialogs = dialogs;
        OpenDataFolderCommand = new RelayCommand(() => DwmHelper.OpenFolder(_paths.RootDirectory));
        OpenLogsFolderCommand = new RelayCommand(() => DwmHelper.OpenFolder(_paths.LogsDirectory));
        CopyVersionCommand = new RelayCommand(CopyVersion);
    }

    public string VersionText => $"Sürüm {AppInfo.Version} · Windows x64";
    public string RuntimeText => $".NET {Environment.Version} · {RuntimeInformation.OSDescription}";
    public string DataFolder => _paths.RootDirectory;
    public string Tagline => "Windows için odaklı bir nişangah stüdyosu ve tıklamaları geçiren masaüstü katmanı.";
    public string Limitations =>
        "Brosshair şeffaf, tıklamaları geçiren ve her zaman üstte kalan bir pencere çizer. Pencereli ve " +
        "çerçevesiz tam ekran oyunlarda çalışır. Özel tam ekran, normal hiçbir masaüstü penceresinin " +
        "katılamadığı ayrı bir flip yolu kullanır, bu yüzden katman orada görünmeyebilir. Brosshair oyunlara " +
        "asla enjeksiyon yapmaz, oyun belleğini okumaz veya hile korumalarını atlatmaya çalışmaz. Yalnızca " +
        "oyunun veya platformun katmanlara izin verdiği yerlerde kullan.";
    public string Privacy => "Her şey bu bilgisayarda kalır. Brosshair'in telemetrisi veya hesapları yoktur. İsteğe bağlı Discord Rich Presence yalnızca yerel Discord istemcinle konuşur ve sadece nişangah adını ve katman durumunu paylaşır.";

    public ICommand OpenDataFolderCommand { get; }
    public ICommand OpenLogsFolderCommand { get; }
    public ICommand CopyVersionCommand { get; }

    private void CopyVersion()
    {
        try
        {
            Clipboard.SetText($"Brosshair {AppInfo.Version} · .NET {Environment.Version} · {RuntimeInformation.OSDescription}");
        }
        catch
        {
            // Clipboard can be locked; ignore.
        }
    }
}
