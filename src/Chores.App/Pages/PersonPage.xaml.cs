using Chores.Core.Data;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

/// <summary>Adds someone to the family, or changes or removes them.</summary>
public partial class PersonPage : ContentPage
{
    private const string AppLink = "https://play.google.com/apps/internaltest/4699341038682901867";

    private readonly EditPersonViewModel _edit;

    public PersonPage(EditPersonViewModel edit)
    {
        InitializeComponent();
        BindingContext = _edit = edit;
        GetCode.IsVisible = !edit.IsNew;
    }

    private void OnRolePicked(Choice role) => _edit.PickRole(role);

    private async void OnGetCode(object? sender, EventArgs e)
    {
        GetCode.IsEnabled = false;
        await ShowCodeAsync();
        GetCode.IsEnabled = true;
    }

    private async void OnSave(object? sender, EventArgs e)
    {
        IsEnabled = false;
        await _edit.SaveAsync();
        if (_edit.IsNew && await DisplayAlertAsync($"{_edit.Name.Trim()} is in the family", "Get a code so they can join on their phone?", "Get a code", "Not now"))
        {
            await ShowCodeAsync();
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

    private async Task ShowCodeAsync()
    {
        string code;
        try
        {
            code = JoinCode.Format(await _edit.CreateJoinCodeAsync());
        }
        catch (Exception e)
        {
            Android.Util.Log.Warn("Chores", $"Making a code failed: {e.Message}");
            await DisplayAlertAsync("No code yet", "Check your connection and try again.", "OK");
            return;
        }

        if (await DisplayAlertAsync(code, $"{_edit.Name.Trim()} types this in the app to join. It works once, until this time tomorrow.", "Send it", "Done"))
        {
            await Share.Default.RequestAsync(new ShareTextRequest(
                $"Install our chores app and join with the code {code}: {AppLink}", "Send the code"));
        }
    }
}
