using CommunityToolkit.Maui.Core;

namespace Chores.App.Pages;

/// <summary>
/// Takes a photo and hands it over. Kids prove a chore is done with it, so there is deliberately
/// no way to pick an existing picture here, and the photo is never saved to the gallery.
/// </summary>
public partial class CameraPage : ContentPage
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan SnapTimeout = TimeSpan.FromSeconds(10);

    private const double SmallExampleWidth = 96;
    private const double BigExampleWidth = 240;

    private readonly string _title;
    private readonly Func<byte[], Task> _use;
    private byte[]? _jpeg;
    private Exception? _problem;

    private CameraPage(string title, string useText, Func<byte[], Task> use, Func<Task<byte[]?>>? findExample)
    {
        InitializeComponent();
        Heading.Text = _title = title;
        Use.Text = useText;
        Camera.ErrorOccurred += OnCameraProblem;
        _use = use;
        if (findExample is not null)
        {
            Example.IsVisible = true;
            Example.Load(findExample);
        }
    }

    /// <summary>
    /// Opens the camera over a page, once it is allowed. If using the photo fails, it can be tried
    /// again. An example stays in the corner to compare with.
    /// </summary>
    public static async Task OpenAsync(
        Page from, string title, string useText, Func<byte[], Task> use, Func<Task<byte[]?>>? findExample = null)
    {
        if (await Permissions.RequestAsync<Permissions.Camera>() == PermissionStatus.Granted)
        {
            await from.Navigation.PushAsync(new CameraPage(title, useText, use, findExample));
        }
        else if (await from.DisplayAlertAsync("The camera is off", "Allow the camera for this app in your phone's settings.", "Open settings", "Not now"))
        {
            AppInfo.ShowSettingsUI();
        }
    }

    // Not when the page appears, which can be before the camera view is ready to start.
    private async void OnCameraLoaded(object? sender, EventArgs e)
    {
        _problem = null;
        using var timeout = new CancellationTokenSource(StartTimeout);
        try
        {
            // The photo is of a chore, so always start with the camera on the back of the phone.
            var cameras = await Camera.GetAvailableCameras(timeout.Token);
            Camera.SelectedCamera = cameras.FirstOrDefault(c => c.Position == CameraPosition.Rear) ?? cameras[0];
            await Camera.StartCameraPreview(timeout.Token);
            if (_problem is not null)
            {
                throw _problem;
            }

            Snap.IsEnabled = true;
        }
        catch (OperationCanceledException) when (!timeout.IsCancellationRequested)
        {
            // The page closed before the camera started.
        }
        catch (Exception problem)
        {
            Android.Util.Log.Warn("Chores", $"The camera didn't start: {problem}");

            // Another app may be using the camera, or the phone may not have one that works.
            await DisplayAlertAsync("The camera didn't start", "Go back and try again.", "OK");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Camera.StopCameraPreview();
    }

    // The camera view mostly reports a failed start here, and doesn't throw it.
    private void OnCameraProblem(object? sender, ErrorOccurredEventArgs e) => _problem ??= e.Exception;

    private async void OnSnap(object? sender, EventArgs e)
    {
        Snap.IsEnabled = false;
        try
        {
            using var timeout = new CancellationTokenSource(SnapTimeout);
            await using var picture = await Camera.CaptureImage(timeout.Token);
            _jpeg = await Task.Run(() => Jpeg.Shrink(picture));
            ShowPhoto(_jpeg);
        }
        catch (Exception problem)
        {
            Android.Util.Log.Warn("Chores", $"The photo wasn't taken: {problem}");

            // Phones fail to take a picture for many reasons. The kid can only try again.
            await DisplayAlertAsync("That didn't work", "The photo wasn't taken. Try again.", "OK");
        }
        finally
        {
            Snap.IsEnabled = true;
        }
    }

    private void OnExampleTapped(object? sender, TappedEventArgs e)
    {
        var isSmall = Example.WidthRequest < BigExampleWidth;
        Example.WidthRequest = isSmall ? BigExampleWidth : SmallExampleWidth;
        Example.HeightRequest = Example.WidthRequest * 4 / 3;
    }

    private void OnRetake(object? sender, EventArgs e)
    {
        _jpeg = null;
        Heading.Text = _title;
        Photo.IsVisible = Check.IsVisible = false;
        Photo.Source = null;
        Snap.IsVisible = true;
    }

    private async void OnUse(object? sender, EventArgs e)
    {
        Use.IsEnabled = false;
        Retake.IsEnabled = false;
        Heading.Text = "Sending…";
        try
        {
            await _use(_jpeg!);
        }
        catch (Exception)
        {
            await DisplayAlertAsync("It didn't send", "Check your connection and try again.", "OK");
            Heading.Text = "Does it look right?";
            Use.IsEnabled = Retake.IsEnabled = true;
            return;
        }

        await Navigation.PopAsync();
    }

    private void ShowPhoto(byte[] jpeg)
    {
        Heading.Text = "Does it look right?";
        Photo.Source = ImageSource.FromStream(() => new MemoryStream(jpeg));
        Photo.IsVisible = Check.IsVisible = true;
        Snap.IsVisible = false;
    }
}
