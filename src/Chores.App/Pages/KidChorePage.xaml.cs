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
        DidIt.IsVisible = today.CanSendWithoutPhoto(chore.ChoreId);
        CameraNote.IsVisible = !DidIt.IsVisible;
    }

    private async void OnDidIt(object? sender, EventArgs e)
    {
        DidIt.IsEnabled = false;
        await _today.SendCommand.ExecuteAsync(_chore.ChoreId);
        await Navigation.PopAsync();
    }
}
