using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Chores.App;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    /// <summary>What the server calls it in the data it sends along with a notification.</summary>
    private const string ItemId = "itemId";

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Screens.Asked = Intent?.GetStringExtra(ItemId);
        base.OnCreate(savedInstanceState);
    }

    // A notification was tapped while the app was already open.
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent?.GetStringExtra(ItemId) is { } item)
        {
            Screens.Open(item);
        }
    }
}
