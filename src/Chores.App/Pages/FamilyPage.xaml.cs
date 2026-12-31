using Chores.Core.ViewModels;

namespace Chores.App.Pages;

/// <summary>Who can use the app.</summary>
public partial class FamilyPage : LivePage
{
    private readonly FamilyViewModel _family;

    public FamilyPage(FamilyViewModel family)
    {
        InitializeComponent();
        BindingContext = _family = family;
    }

    protected override void Start() => _family.Show();

    protected override void Stop() => _family.Hide();

    private async void OnAdd(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new PersonPage(_family.Edit()));

    private async void OnPersonTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: FamilyRow row })
        {
            await Navigation.PushAsync(new PersonPage(_family.Edit(row.Person)));
        }
    }
}
