using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class ParentReviewPage : ContentPage
{
    private readonly ReviewViewModel _review;

    public ParentReviewPage(ReviewViewModel review)
    {
        InitializeComponent();
        BindingContext = _review = review;
        Examples.Show("Your example", review.Examples, review.FindExampleAsync);
        if (review.HasPhoto)
        {
            Photo.Load(review.FindPhotoAsync);
        }
    }

    private void OnNoteChanged(object? sender, TextChangedEventArgs e) =>
        SendBack.IsEnabled = !string.IsNullOrWhiteSpace(e.NewTextValue);

    private async void OnApprove(object? sender, EventArgs e) => await DecideAsync(_review.ApproveAsync);

    private async void OnSendBack(object? sender, EventArgs e) =>
        await DecideAsync(() => _review.SendBackAsync(Note.Text.Trim()));

    private async Task DecideAsync(Func<Task> decide)
    {
        Approve.IsEnabled = SendBack.IsEnabled = false;
        await decide();
        await Navigation.PopAsync();
    }
}
