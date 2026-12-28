using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using AndroidPlatform = Microsoft.Maui.Controls.PlatformConfiguration.Android;
using TabbedPage = Microsoft.Maui.Controls.TabbedPage;

namespace Chores.App.Pages;

/// <summary>Someone's screens, with tabs along the bottom.</summary>
public sealed class Tabs : TabbedPage
{
    public Tabs(params (string Title, string Icon, Page Page)[] tabs)
    {
        On<AndroidPlatform>().SetToolbarPlacement(ToolbarPlacement.Bottom).SetIsSwipePagingEnabled(false);
        BarBackgroundColor = Colors.White;
        SelectedTabColor = (Color)Microsoft.Maui.Controls.Application.Current!.Resources["Blue"];
        UnselectedTabColor = (Color)Microsoft.Maui.Controls.Application.Current.Resources["Muted"];

        foreach (var (title, icon, page) in tabs)
        {
            Children.Add(new NavigationPage(page) { Title = title, IconImageSource = icon });
        }
    }
}
