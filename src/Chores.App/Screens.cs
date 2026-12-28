using Chores.App.Pages;
using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.App;

/// <summary>Switches between signing in and a person's own screens, with no way back in between.</summary>
public sealed class Screens(IServiceProvider services)
{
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
        var store = services.GetRequiredService<IFamilyStore>();
        var photos = services.GetRequiredService<IPhotoStore>();
        var ui = services.GetRequiredService<IUiThread>();
        var clock = services.GetRequiredService<TimeProvider>();
        var account = services.GetRequiredService<Data.Account>();

        var history = new HistoryPage(new(store, photos, ui, clock, person));

        Show(person.Role == Role.Kid
            ? new Tabs(
                ("Today", "tab_chores.png", new KidTodayPage(person, new(store, photos, ui, clock), account, this)),
                ("My score", "tab_history.png", history))
            : new Tabs(
                ("Home", "tab_home.png", new ParentHomePage(person, new(store, photos, ui, clock), account, this)),
                ("Chores", "tab_chores.png", new ParentChoresPage(new(store, photos, ui, clock))),
                ("History", "tab_history.png", history)));
        Data.Phone.Register(person.Id);
    }

    private static void Show(Page page) => Application.Current!.Windows[0].Page = page;
}
