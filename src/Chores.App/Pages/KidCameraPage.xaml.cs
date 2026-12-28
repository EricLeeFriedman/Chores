using Chores.Core.ViewModels;
using CommunityToolkit.Maui.Core;

namespace Chores.App.Pages;

/// <summary>
/// Takes the photo that proves a chore is done. It only uses the live camera: there is
/// deliberately no way to pick an existing picture, and the photo is never saved to the gallery.
/// </summary>
public partial class KidCameraPage : ContentPage
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan SnapTimeout = TimeSpan.FromSeconds(10);

    private readonly ChoreRow _chore;
    private readonly KidTodayViewModel _today;
    private byte[]? _jpeg;

    public KidCameraPage(ChoreRow chore, KidTodayViewModel today)
    {
        InitializeComponent();
        BindingContext = _chore = chore;
        _today = today;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // The photo is of a chore, so always start with the camera on the back of the phone.
            using var timeout = new CancellationTokenSource(StartTimeout);
            var cameras = await Camera.GetAvailableCameras(timeout.Token);
            Camera.SelectedCamera = cameras.FirstOrDefault(c => c.Position == CameraPosition.Rear) ?? cameras[0];
            await Camera.StartCameraPreview(timeout.Token);
            Snap.IsEnabled = true;
        }
        catch (Exception)
        {
            // Another app may be using the camera, or the phone may not have one that works.
            await DisplayAlertAsync("The camera didn't start", "Go back and try again.", "OK");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Camera.StopCameraPreview();
    }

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
        catch (Exception)
        {
            // Phones fail to take a picture for many reasons. The kid can only try again.
            await DisplayAlertAsync("That didn't work", "The photo wasn't taken. Try again.", "OK");
        }
        finally
        {
            Snap.IsEnabled = true;
        }
    }

    private void OnRetake(object? sender, EventArgs e)
    {
        _jpeg = null;
        Heading.Text = _chore.Name;
        Photo.IsVisible = Check.IsVisible = false;
        Photo.Source = null;
        Snap.IsVisible = true;
    }

    private async void OnSend(object? sender, EventArgs e)
    {
        Send.IsEnabled = false;
        Retake.IsEnabled = false;
        Heading.Text = "Sending…";
        try
        {
            await _today.SendAsync(_chore.ChoreId, _jpeg);
        }
        catch (Exception)
        {
            await DisplayAlertAsync("It didn't send", "Check your connection and try again.", "OK");
            Heading.Text = "Does it look right?";
            Send.IsEnabled = Retake.IsEnabled = true;
            return;
        }

        // Skip the chore's own page on the way back to today's list.
        Navigation.RemovePage(Navigation.NavigationStack[^2]);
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
