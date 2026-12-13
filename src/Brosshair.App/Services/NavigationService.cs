namespace Brosshair.App.Services;

/// <summary>Decouples page view models from the shell that owns navigation.</summary>
public sealed class NavigationService
{
    public event Action<string>? NavigateRequested;

    public void Navigate(string key) => NavigateRequested?.Invoke(key);
}

/// <summary>Implemented by pages that refresh expensive data when shown.</summary>
public interface IActivatablePage
{
    void OnNavigatedTo();
}
