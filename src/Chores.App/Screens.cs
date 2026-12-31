using Chores.App.Data;
using Chores.App.Pages;
using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.App;

/// <summary>Switches between signing in and a person's own screens, with no way back in between.</summary>
public sealed class Screens(IServiceProvider services, Account account, IUiThread ui, TimeProvider clock)
{
    private SampleFamily? _sample;
    private bool _isSample;

    /// <summary>The item in the notification that was just tapped. The parents' home screen opens it.</summary>
    public static string? Asked { get; set; }

    public static void Open(string itemId)
    {
        Asked = itemId;
        (Application.Current?.Windows.FirstOrDefault()?.Page as Tabs)?.ShowFirst();
    }

    public Page CreateSignIn() => new NavigationPage(services.GetRequiredService<SignInPage>());

    public void ShowSignIn() => Show(CreateSignIn());

    public void ShowHome(Person person)
    {
        ShowHome(person, services.GetRequiredService<IFamilyStore>(), services.GetRequiredService<IPhotoStore>());
        Phone.Register(person.Id);
    }

    /// <summary>
    /// Opens a made-up family instead of a real one. It stays the same until the app closes, so what
    /// the kid sends can be approved as the parent.
    /// </summary>
    public void ShowSample(Role role)
    {
        _sample ??= new SampleFamily(clock);
        _isSample = true;
        ShowHome(role == Role.Kid ? SampleFamily.Kid : SampleFamily.Parent, _sample.Store, _sample.Photos);
    }

    public async Task SignOutAsync(Page page)
    {
        if (!_isSample)
        {
            if (await account.NeedsCodeToReturnAsync()
                && !await page.DisplayAlertAsync("Sign out?", "You'll need a new code from a parent to join again.", "Sign out", "Cancel"))
            {
                return;
            }

            await account.SignOutAsync();
        }

        _isSample = false;
        ShowSignIn();
    }

    private void ShowHome(Person person, IFamilyStore store, IPhotoStore photos)
    {
        var history = new HistoryPage(new(store, photos, ui, clock, person));

        Show(person.Role == Role.Kid
            ? new Tabs(
                ("Today", "tab_chores.png", new KidTodayPage(person, new(store, photos, ui, clock), this)),
                ("My score", "tab_history.png", history))
            : new Tabs(
                ("Home", "tab_home.png", new ParentHomePage(person, new(store, photos, ui, clock), this)),
                ("Chores", "tab_chores.png", new ParentChoresPage(new(store, photos, ui, clock))),
                ("History", "tab_history.png", history)));
    }

    private static void Show(Page page) => Application.Current!.Windows[0].Page = page;
}
