using Chores.App.Data;
using Chores.Core.Model;

namespace Chores.App.Pages;

/// <summary>Where the app starts. Someone who is already signed in goes straight to their own screen.</summary>
public partial class SignInPage : ContentPage
{
    private readonly Account _account;
    private readonly Screens _screens;
    private bool _started;

    public SignInPage(Account account, Screens screens)
    {
        InitializeComponent();
        _account = account;
        _screens = screens;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Google's account picker covers this page and then brings it back.
        if (!_started)
        {
            _started = true;
            await ContinueAsync(() => Task.FromResult(true));
        }
    }

    private async void OnJoin(object? sender, EventArgs e)
    {
        var wrong = false;
        await ContinueAsync(async () => !(wrong = !await _account.JoinAsync(Code.Text ?? "")));
        if (wrong)
        {
            Message.Text = "That code didn't work. Check it, or ask a parent for a new one.";
        }
    }

    private async void OnGoogleSignIn(object? sender, EventArgs e) =>
        await ContinueAsync(() => _account.SignInAsync(Platform.CurrentActivity!));

    private async void OnSample(object? sender, EventArgs e)
    {
        const string AsParent = "As a parent";
        const string AsKid = "As a kid";
        var choice = await DisplayActionSheetAsync("Look around", "Cancel", null, AsParent, AsKid);
        if (choice is AsParent or AsKid)
        {
            _screens.ShowSample(choice == AsKid ? Role.Kid : Role.Parent);
        }
    }

    private async void OnTestSignIn(object? sender, EventArgs e) =>
        await ContinueAsync(async () =>
        {
            await _account.SignInToTestAsync(((Button)sender!).Text.ToLowerInvariant());
            return true;
        });

    /// <summary>Signs in, then opens the person's own screen or says why it can't.</summary>
    private async Task ContinueAsync(Func<Task<bool>> signIn)
    {
        Choices.IsVisible = false;
        Busy.IsRunning = true;
        Message.Text = "";

        try
        {
            if (await signIn() && await _account.FindPersonAsync() is { } person)
            {
                _screens.ShowHome(person);
                return;
            }
        }
        catch (NotInFamilyException e)
        {
            Message.Text = e.Email is null
                ? "This phone isn't in the family anymore. Ask a parent for a new code."
                : $"{e.Email} isn't in the family yet. Ask a parent to add it, or pick another account.";
        }
        catch (Exception e)
        {
            Android.Util.Log.Warn("Chores", $"Signing in failed: {e}");
            Message.Text = "Signing in didn't work. Check your connection and try again.";
        }

        Busy.IsRunning = false;
        var isTest = await _account.IsTestAsync();
        TestSignIn.IsVisible = isTest;
        GoogleSignIn.IsVisible = !isTest;
        Choices.IsVisible = true;
    }
}
