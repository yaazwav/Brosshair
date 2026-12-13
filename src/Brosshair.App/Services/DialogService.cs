using System.Windows;
using Microsoft.Win32;

namespace Brosshair.App.Services;

public sealed class DialogService : IDialogService
{
    public Task<string?> PromptAsync(string title, string label, string? initialValue = null, string? placeholder = null)
    {
        var window = new Views.Dialogs.PromptWindow(title, label, initialValue, placeholder)
        {
            Owner = Application.Current.MainWindow
        };
        var result = window.ShowDialog() == true ? window.Result : null;
        return Task.FromResult(result);
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmText = "Onayla", bool danger = false)
    {
        var window = new Views.Dialogs.MessageWindow(title, message, confirmText, "İptal", danger)
        {
            Owner = Application.Current.MainWindow
        };
        return Task.FromResult(window.ShowDialog() == true);
    }

    public Task ShowAsync(string title, string message)
    {
        var window = new Views.Dialogs.MessageWindow(title, message, "Tamam", null, false)
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
        return Task.CompletedTask;
    }

    public Task ShowShareCodeAsync(string title, string presetName, string code)
    {
        var window = new Views.Dialogs.ShareCodeWindow(title, presetName, code)
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
        return Task.CompletedTask;
    }

    public Task<ShareCodeInput?> PromptShareCodeAsync(string title)
    {
        var window = new Views.Dialogs.ImportShareCodeWindow(title)
        {
            Owner = Application.Current.MainWindow
        };
        var result = window.ShowDialog() == true ? window.Result : null;
        return Task.FromResult(result);
    }

    public string? PickOpenFile(string title, string filter, string? initialDirectory = null)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = filter,
            CheckFileExists = true,
            Multiselect = false
        };
        if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
            dialog.InitialDirectory = initialDirectory;
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickSaveFile(string title, string filter, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = defaultFileName,
            AddExtension = true,
            OverwritePrompt = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void OpenFolder(string path) => Interop.DwmHelper.OpenFolder(path);
}
