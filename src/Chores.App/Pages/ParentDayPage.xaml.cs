using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class ParentDayPage : LivePage
{
    private readonly ParentDayViewModel _day;

    public ParentDayPage(ParentDayViewModel day)
    {
        InitializeComponent();
        BindingContext = _day = day;
    }

    protected override void Start() => _day.Show();

    protected override void Stop() => _day.Hide();

    private async void OnAction(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: DayRow row })
        {
            await (row.Status == ItemStatus.Waiting ? OpenAsync(row) : _day.ToggleDoneAsync(row));
        }
    }

    private async void OnChoreTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: DayRow { CanOpen: true } row })
        {
            await OpenAsync(row);
        }
    }

    private async void OnExcuse(object? sender, EventArgs e) => await _day.ToggleExcusedAsync();

    private Task OpenAsync(DayRow row) => Navigation.PushAsync(new ParentReviewPage(_day.Review(row)));
}
