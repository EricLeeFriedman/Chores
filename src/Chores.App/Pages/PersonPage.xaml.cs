using Chores.Core.ViewModels;

namespace Chores.App.Pages;

/// <summary>Adds someone to the family, or changes or removes them.</summary>
public partial class PersonPage : ContentPage
{
    private const string AppLink = "https://github.com/EricLeeFriedman/Chores/releases/latest/download/chores.apk";

    private readonly EditPersonViewModel _edit;

    public PersonPage(EditPersonViewModel edit)
    {
        InitializeComponent();
        BindingContext = _edit = edit;
        Send.IsVisible = edit.CanRemove;
    }

    private void OnRolePicked(Choice role) => _edit.PickRole(role);

    private async void OnSend(object? sender, EventArgs e) => await SendAppAsync();

    private async void OnSave(object? sender, EventArgs e)
    {
        IsEnabled = false;
        await _edit.SaveAsync();
        if (_edit.IsNew && await DisplayAlertAsync($"{_edit.Name.Trim()} is in the family", "Send them the app so they can sign in?", "Send", "Not now"))
        {
            await SendAppAsync();
        }

        await Navigation.PopAsync();
    }

    private async void OnRemove(object? sender, EventArgs e)
    {
        if (await DisplayAlertAsync($"Remove {_edit.Title}?", "They can't use the app anymore. Their chores and history come back if you add them again.", "Remove", "Cancel"))
        {
            IsEnabled = false;
            await _edit.RemoveAsync();
            await Navigation.PopAsync();
        }
    }

    private Task SendAppAsync() => Share.Default.RequestAsync(new ShareTextRequest(
        $"Install our chores app, then sign in with {_edit.Email.Trim()}: {AppLink}", "Send the app"));
}
