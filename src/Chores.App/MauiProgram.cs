using Chores.App.Pages;
using Chores.Core.Data;

namespace Chores.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Figtree-Regular.ttf", "Body");
                fonts.AddFont("Figtree-SemiBold.ttf", "BodySemiBold");
                fonts.AddFont("Figtree-Bold.ttf", "BodyBold");
                fonts.AddFont("BricolageGrotesque-ExtraBold.ttf", "Heading");
            });

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IUiThread, UiThread>();
        builder.Services.AddSingleton<IFamilyStore, SampleFamilyStore>();
        builder.Services.AddSingleton<StartPage>();

        return builder.Build();
    }
}
