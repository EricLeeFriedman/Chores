using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class KidTodayPage : LivePage
{
    private readonly Person _kid;
    private readonly KidTodayViewModel _today;
    private readonly Screens _screens;

    public KidTodayPage(Person kid, KidTodayViewModel today, Screens screens)
    {
        InitializeComponent();
        _kid = kid;
        BindingContext = _today = today;
        _screens = screens;
    }

    protected override void Start() => _today.Show(_kid);

    protected override void Stop() => _today.Hide();

    private async void OnSignOut(object? sender, EventArgs e) => await _screens.SignOutAsync(this);

    private async void OnChoreTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: ChoreRow { Status: ItemStatus.ToDo or ItemStatus.SentBack } row })
        {
            await Navigation.PushAsync(new KidChorePage(row, _today));
        }
    }
}
