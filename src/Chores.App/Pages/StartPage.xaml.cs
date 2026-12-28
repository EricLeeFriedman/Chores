using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.App.Pages;

/// <summary>Stands in for sign-in until the app is connected to real accounts.</summary>
public partial class StartPage : ContentPage
{
    private readonly IFamilyStore _store;
    private readonly IUiThread _ui;
    private readonly TimeProvider _clock;

    public StartPage(IFamilyStore store, IUiThread ui, TimeProvider clock)
    {
        InitializeComponent();
        _store = store;
        _ui = ui;
        _clock = clock;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        BindableLayout.SetItemsSource(People, await _store.GetPeopleAsync());
    }

    private async void OnPersonClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Person person })
        {
            await Navigation.PushAsync(person.Role == Role.Kid
                ? new KidTodayPage(person, new(_store, _ui, _clock))
                : new ParentHomePage(person, new(_store, _ui, _clock)));
        }
    }
}
