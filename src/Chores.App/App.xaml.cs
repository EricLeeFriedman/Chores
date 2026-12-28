namespace Chores.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    // Pages use the styles in App.xaml, so they can only be created once those have loaded.
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(_services.GetRequiredService<Screens>().CreateSignIn())
        {
            // White clock and icons, because the bar behind them is dark blue.
            StatusBarTheme = StatusBarTheme.Dark,
        };
}
