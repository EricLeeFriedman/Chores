using System.Globalization;
using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chores.Core.ViewModels;

/// <summary>The kid's list for today and whether they are cleared.</summary>
public sealed partial class KidTodayViewModel(IFamilyStore store, IUiThread ui, TimeProvider clock) : ObservableObject
{
    private Person? _kid;
    private KidDay? _day;

    [ObservableProperty]
    public partial string Greeting { get; private set; } = "";

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial string Progress { get; private set; } = "";

    [ObservableProperty]
    public partial double ProgressFraction { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<ChoreRow> Chores { get; private set; } = [];

    /// <summary>Call each time the screen appears, so a new day shows a new list.</summary>
    public async Task ShowAsync(Person kid)
    {
        _kid = kid;
        store.DayChanged -= OnDayChanged;
        store.DayChanged += OnDayChanged;

        var today = Today;
        var days = await store.GetDaysAsync(kid.Id, today, today);
        Show(days[0]);
    }

    public void Hide() => store.DayChanged -= OnDayChanged;

    /// <summary>Sends a chore that doesn't need a photo.</summary>
    [RelayCommand]
    private async Task SendAsync(string choreId)
    {
        if (_day is { } day)
        {
            Show(await store.UpdateDayAsync(day.KidId, day.Date, d => d.Send(choreId, clock.GetLocalNow())));
        }
    }

    public bool CanSendWithoutPhoto(string choreId) =>
        _day?.Items.FirstOrDefault(i => i.ChoreId == choreId) is
        {
            NeedsPhoto: false,
            Status: ItemStatus.ToDo or ItemStatus.SentBack,
        };

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private void OnDayChanged(KidDay day) => ui.Post(() =>
    {
        if (day.KidId == _kid?.Id && day.Date == Today)
        {
            Show(day);
        }
    });

    private void Show(KidDay day)
    {
        if (_kid is null)
        {
            return;
        }

        _day = day;
        Greeting = $"{_kid.Name}, {day.Date.ToString("dddd", CultureInfo.InvariantCulture)}";
        Status = day.IsCleared ? "Cleared" : "Not cleared yet";
        Progress = day switch
        {
            { Excused: true } => "Today is excused",
            { Items.Count: 0 } => "Nothing to do today",
            _ => $"{day.ApprovedCount} of {day.Items.Count} approved",
        };
        ProgressFraction = day.IsCleared ? 1 : (double)day.ApprovedCount / day.Items.Count;
        Chores = [.. day.Items.OrderBy(i => Order(i.Status)).Select(ChoreRow.From)];
    }

    // What the kid can act on comes first.
    private static int Order(ItemStatus status) => status switch
    {
        ItemStatus.SentBack => 0,
        ItemStatus.ToDo => 1,
        ItemStatus.Waiting => 2,
        _ => 3,
    };
}
