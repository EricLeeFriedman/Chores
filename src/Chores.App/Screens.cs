using Chores.App.Pages;
using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.App;

/// <summary>Switches between signing in and a person's own screens, with no way back in between.</summary>
public sealed class Screens(IServiceProvider services)
{
    public Page CreateSignIn() => new NavigationPage(services.GetRequiredService<SignInPage>());

    public void ShowSignIn() => Show(CreateSignIn());

    public void ShowHome(Person person)
    {
        var store = services.GetRequiredService<IFamilyStore>();
        var photos = services.GetRequiredService<IPhotoStore>();
        var ui = services.GetRequiredService<IUiThread>();
        var clock = services.GetRequiredService<TimeProvider>();
        var account = services.GetRequiredService<Data.Account>();

        Show(person.Role == Role.Kid
            ? new NavigationPage(new KidTodayPage(person, new(store, photos, ui, clock), account, this))
            : new ParentTabs(
                new ParentHomePage(person, new(store, photos, ui, clock), account, this),
                new ParentChoresPage(new(store, photos, ui, clock))));
        Data.Phone.Register(person.Id);
    }

    private static void Show(Page page) => Application.Current!.Windows[0].Page = page;
}
