using Chores.App.Pages;

namespace Chores.App;

public partial class App : Application
{
    private readonly StartPage _start;

    public App(StartPage start)
    {
        InitializeComponent();
        _start = start;
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(new NavigationPage(_start));
}
