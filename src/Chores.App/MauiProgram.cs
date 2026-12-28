using Chores.App.Data;
using Chores.App.Pages;
using Chores.Core.Data;
using CommunityToolkit.Maui;

namespace Chores.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkitCamera()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Figtree-Regular.ttf", "Body");
                fonts.AddFont("Figtree-SemiBold.ttf", "BodySemiBold");
                fonts.AddFont("Figtree-Bold.ttf", "BodyBold");
                fonts.AddFont("BricolageGrotesque-ExtraBold.ttf", "Heading");
            });

        builder.Services.AddSingleton<TimeProvider, FamilyClock>();
        builder.Services.AddSingleton<IUiThread, UiThread>();
        builder.Services.AddSingleton<IFamilyStore, FirebaseFamilyStore>();
        builder.Services.AddSingleton<IPhotoStore, FirebasePhotoStore>();
        builder.Services.AddSingleton<Account>();
        builder.Services.AddSingleton<Screens>();
        builder.Services.AddTransient<SignInPage>();

        return builder.Build();
    }
}
