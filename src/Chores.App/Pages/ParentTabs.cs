using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using AndroidPlatform = Microsoft.Maui.Controls.PlatformConfiguration.Android;
using TabbedPage = Microsoft.Maui.Controls.TabbedPage;

namespace Chores.App.Pages;

/// <summary>A parent's screens, with tabs along the bottom.</summary>
public sealed class ParentTabs : TabbedPage
{
    public ParentTabs(ParentHomePage home, ParentChoresPage chores)
    {
        On<AndroidPlatform>().SetToolbarPlacement(ToolbarPlacement.Bottom).SetIsSwipePagingEnabled(false);
        BarBackgroundColor = Colors.White;
        SelectedTabColor = (Color)Microsoft.Maui.Controls.Application.Current!.Resources["Blue"];
        UnselectedTabColor = (Color)Microsoft.Maui.Controls.Application.Current.Resources["Muted"];

        Children.Add(new NavigationPage(home) { Title = "Home", IconImageSource = "tab_home.png" });
        Children.Add(new NavigationPage(chores) { Title = "Chores", IconImageSource = "tab_chores.png" });
    }
}
