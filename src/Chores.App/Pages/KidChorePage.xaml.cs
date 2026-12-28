using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class KidChorePage : ContentPage
{
    private readonly ChoreRow _chore;
    private readonly KidTodayViewModel _today;

    public KidChorePage(ChoreRow chore, KidTodayViewModel today)
    {
        InitializeComponent();
        BindingContext = _chore = chore;
        _today = today;
        DidIt.IsVisible = !chore.NeedsPhoto;
        TakePhoto.IsVisible = chore.NeedsPhoto;
    }

    private async void OnDidIt(object? sender, EventArgs e)
    {
        DidIt.IsEnabled = false;
        await _today.SendAsync(_chore.ChoreId);
        await Navigation.PopAsync();
    }

    private async void OnTakePhoto(object? sender, EventArgs e)
    {
        if (await Permissions.RequestAsync<Permissions.Camera>() == PermissionStatus.Granted)
        {
            await Navigation.PushAsync(new KidCameraPage(_chore, _today));
        }
        else if (await DisplayAlertAsync("The camera is off", "Allow the camera for this app in your phone's settings.", "Open settings", "Not now"))
        {
            AppInfo.ShowSettingsUI();
        }
    }
}
