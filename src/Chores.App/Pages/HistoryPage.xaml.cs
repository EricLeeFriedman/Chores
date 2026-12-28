using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class HistoryPage : LivePage
{
    private readonly HistoryViewModel _history;

    public HistoryPage(HistoryViewModel history)
    {
        InitializeComponent();
        BindingContext = _history = history;
    }

    protected override void Start() => _history.Show();

    protected override void Stop() => _history.Hide();

    private void OnKidPicked(Choice kid) => _history.PickKid(kid);

    private void OnWeekPicked(Choice week) => _history.PickWeek(week);

    private async void OnDayTapped(object? sender, TappedEventArgs e)
    {
        if (_history.IsParent && sender is Border { BindingContext: HistoryRow row })
        {
            await Navigation.PushAsync(new ParentDayPage(_history.Open(row)));
        }
    }
}
