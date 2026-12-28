using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class ParentHomePage : ContentPage
{
    private readonly Person _parent;
    private readonly ParentHomeViewModel _home;

    public ParentHomePage(Person parent, ParentHomeViewModel home)
    {
        InitializeComponent();
        _parent = parent;
        BindingContext = _home = home;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _home.ShowAsync(_parent);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _home.Hide();
    }

    private async void OnReview(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: WaitingRow row })
        {
            await Navigation.PushAsync(new ParentReviewPage(row, _home));
        }
    }
}
