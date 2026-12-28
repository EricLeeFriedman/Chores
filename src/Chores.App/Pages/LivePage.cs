namespace Chores.App.Pages;

/// <summary>
/// A page that shows live data. It stops while it is covered or the app is in the background, and
/// starts fresh when it comes back, which may be on another day.
/// </summary>
public abstract class LivePage : ContentPage
{
    private Window? _window;

    protected abstract void Start();

    protected abstract void Stop();

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _window = Window;
        _window.Resumed += OnResumed;
        _window.Stopped += OnStopped;
        Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_window is { } window)
        {
            window.Resumed -= OnResumed;
            window.Stopped -= OnStopped;
            _window = null;
        }

        Stop();
    }

    private void OnResumed(object? sender, EventArgs e) => Start();

    private void OnStopped(object? sender, EventArgs e) => Stop();
}
