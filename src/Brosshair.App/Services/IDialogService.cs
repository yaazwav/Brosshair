namespace Brosshair.App.Services;

public sealed record ShareCodeInput(string Code, bool AddToFavorites);

public interface IDialogService
{
    Task<string?> PromptAsync(string title, string label, string? initialValue = null, string? placeholder = null);
    Task<bool> ConfirmAsync(string title, string message, string confirmText = "Onayla", bool danger = false);
    Task ShowAsync(string title, string message);
    Task ShowShareCodeAsync(string title, string presetName, string code);
    Task<ShareCodeInput?> PromptShareCodeAsync(string title);
    string? PickOpenFile(string title, string filter, string? initialDirectory = null);
    string? PickSaveFile(string title, string filter, string defaultFileName);
    void OpenFolder(string path);
}
