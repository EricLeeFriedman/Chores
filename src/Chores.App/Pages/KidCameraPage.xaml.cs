using Chores.Core.ViewModels;

namespace Chores.App.Pages;

/// <summary>
/// Takes the photo that proves a chore is done. It only uses the live camera: there is
/// deliberately no way to pick an existing picture, and the photo is never saved to the gallery.
/// </summary>
public partial class KidCameraPage : ContentPage
{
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
        await _today.SendAsync(_chore.ChoreId, _jpeg);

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
