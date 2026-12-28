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
        Examples.Show("What done looks like", chore.Examples, today.FindExampleAsync);
    }

    private async void OnDidIt(object? sender, EventArgs e)
    {
        DidIt.IsEnabled = false;
        await _today.SendAsync(_chore.ChoreId);
        await Navigation.PopAsync();
    }

    private async void OnTakePhoto(object? sender, EventArgs e) =>
        await CameraPage.OpenAsync(
            this,
            _chore.Name,
            "Send",
            async jpeg =>
            {
                await _today.SendAsync(_chore.ChoreId, jpeg);

                // Go straight back to today's list from the camera.
                Navigation.RemovePage(this);
            },
            _chore.Examples is [var example, ..] ? () => _today.FindExampleAsync(example) : null);
}
