using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class ParentReviewPage : ContentPage
{
    private readonly WaitingRow _row;
    private readonly ParentHomeViewModel _home;

    public ParentReviewPage(WaitingRow row, ParentHomeViewModel home)
    {
        InitializeComponent();
        BindingContext = _row = row;
        _home = home;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Photo.Source is null && await _home.FindPhotoAsync(_row) is { } jpeg)
        {
            Photo.Source = ImageSource.FromStream(() => new MemoryStream(jpeg));
            Photo.IsVisible = true;
        }
    }

    private void OnNoteChanged(object? sender, TextChangedEventArgs e) =>
        SendBack.IsEnabled = !string.IsNullOrWhiteSpace(e.NewTextValue);

    private async void OnApprove(object? sender, EventArgs e) =>
        await DecideAsync(() => _home.ApproveCommand.ExecuteAsync(_row));

    private async void OnSendBack(object? sender, EventArgs e) =>
        await DecideAsync(() => _home.SendBackAsync(_row, Note.Text.Trim()));

    private async Task DecideAsync(Func<Task> decide)
    {
        Approve.IsEnabled = SendBack.IsEnabled = false;
        await decide();
        await Navigation.PopAsync();
    }
}
