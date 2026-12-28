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
        if (_row.PhotoId is null || Photo.Source is not null)
        {
            return;
        }

        PhotoStatus.IsVisible = true;
        PhotoStatus.Text = "Loading the photo…";
        try
        {
            if (await _home.FindPhotoAsync(_row) is { } jpeg)
            {
                Photo.Source = ImageSource.FromStream(() => new MemoryStream(jpeg));
                Photo.IsVisible = true;
                PhotoStatus.IsVisible = false;
            }
            else
            {
                PhotoStatus.Text = "The photo has been deleted.";
            }
        }
        catch (Exception)
        {
            PhotoStatus.Text = "The photo didn't load. Check your connection, then go back and open this again.";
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
