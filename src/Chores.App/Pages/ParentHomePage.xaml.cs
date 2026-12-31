using System.ComponentModel;
using Chores.App.Data;
using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class ParentHomePage : LivePage
{
    private readonly Person _parent;
    private readonly ParentHomeViewModel _home;
    private readonly Account _account;
    private readonly Screens _screens;

    public ParentHomePage(Person parent, ParentHomeViewModel home, Account account, Screens screens)
    {
        InitializeComponent();
        _parent = parent;
        BindingContext = _home = home;
        _home.PropertyChanged += OnHomeChanged;
        _account = account;
        _screens = screens;
    }

    protected override void Start() => _home.Show(_parent);

    protected override void Stop()
    {
        _home.Hide();
        Screens.Asked = null;
    }

    private async void OnHomeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(_home.Waiting) && _home.Waiting.FirstOrDefault(w => w.ItemId == Screens.Asked) is { } row)
        {
            Screens.Asked = null;
            await Navigation.PushAsync(new ParentReviewPage(_home.Review(row)));
        }
    }

    private async void OnFamily(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new FamilyPage(_home.OpenFamily()));

    private async void OnSignOut(object? sender, EventArgs e)
    {
        if (await _account.NeedsCodeToReturnAsync()
            && !await DisplayAlertAsync("Sign out?", "You'll need a new code from a parent to join again.", "Sign out", "Cancel"))
        {
            return;
        }

        await _account.SignOutAsync();
        _screens.ShowSignIn();
    }

    private async void OnReview(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: WaitingRow row })
        {
            await Navigation.PushAsync(new ParentReviewPage(_home.Review(row)));
        }
    }

    private async void OnKidTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: KidCard card })
        {
            await Navigation.PushAsync(new ParentDayPage(_home.Open(card)));
        }
    }
}
