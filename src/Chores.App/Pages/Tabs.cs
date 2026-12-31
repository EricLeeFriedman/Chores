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
        var colors = Microsoft.Maui.Controls.Application.Current!.Resources;
        BarBackgroundColor = (Color)colors["Surface"];
        SelectedTabColor = (Color)colors["LightBlue"];
        UnselectedTabColor = (Color)colors["Muted"];

        foreach (var (title, icon, page) in tabs)
        {
            Children.Add(new NavigationPage(page) { Title = title, IconImageSource = icon });
        }
    }

    /// <summary>Goes back to where the app opens, whatever is showing now.</summary>
    public async void ShowFirst()
    {
        CurrentPage = Children[0];
        await CurrentPage.Navigation.PopToRootAsync(animated: false);
    }
}
