using Chores.App.Data;
using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class KidTodayPage : LivePage
{
    private readonly Person _kid;
    private readonly KidTodayViewModel _today;
    private readonly Account _account;
    private readonly Screens _screens;

    public KidTodayPage(Person kid, KidTodayViewModel today, Account account, Screens screens)
    {
        InitializeComponent();
        _kid = kid;
        BindingContext = _today = today;
        _account = account;
        _screens = screens;
    }

    protected override void Start() => _today.Show(_kid);

    protected override void Stop() => _today.Hide();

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

    private async void OnChoreTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: ChoreRow { Status: ItemStatus.ToDo or ItemStatus.SentBack } row })
        {
            await Navigation.PushAsync(new KidChorePage(row, _today));
        }
    }
}
