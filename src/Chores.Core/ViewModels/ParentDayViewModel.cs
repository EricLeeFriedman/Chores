using System.Globalization;
using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>A chore on one kid's day, as a parent sees it. The action is what its button does.</summary>
public sealed record DayRow(DayItem Item, string Detail, string? Action)
{
    public string Name => Item.Name;

    public ItemStatus Status => Item.Status;

    public bool HasAction => Action is not null;

    /// <summary>There is something to look at once the kid has sent it.</summary>
    public bool CanOpen => Item.SentAt is not null;
}

/// <summary>Everything about one kid's day, where a parent can also settle things without the kid.</summary>
public sealed partial class ParentDayViewModel(
    IFamilyStore store, IPhotoStore photos, IUiThread ui, TimeProvider clock, Person parent, Person kid, DateOnly date) : ObservableObject
{
    // Null until first reported.
    private Dictionary<string, string>? _names;
    private KidDay? _day;
    private IDisposable? _peopleWatch;
    private IDisposable? _dayWatch;
    private int _showing;

    public string Title => $"{kid.Name}'s {date.ToString("dddd", CultureInfo.InvariantCulture)}";

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<DayRow> Chores { get; private set; } = [];

    [ObservableProperty]
    public partial bool CanExcuse { get; private set; }

    [ObservableProperty]
    public partial string ExcuseDetail { get; private set; } = "";

    [ObservableProperty]
    public partial string ExcuseAction { get; private set; } = "";

    public void Show()
    {
        Hide();
        var showing = _showing;
        _peopleWatch = store.WatchPeople(people => Update(() => _names = people.ToDictionary(p => p.Id, p => p.Name)));
        _dayWatch = store.WatchDays(kid.Id, date, date, days => Update(() =>
            _day = days.FirstOrDefault() ?? new KidDay { KidId = kid.Id, Date = date }));

        void Update(Action update) => ui.Post(() =>
        {
            // Skip anything still queued from before the screen was hidden.
            if (showing == _showing)
            {
                update();
                Refresh();
            }
        });
    }

    public void Hide()
    {
        _showing++;
        _peopleWatch?.Dispose();
        _dayWatch?.Dispose();
    }

    public ReviewViewModel Review(DayRow row) => new(store, photos, clock, parent, _day!, row.Item, row.Detail);

    /// <summary>Marks a chore done after seeing it in person, or takes that back.</summary>
    public Task ToggleDoneAsync(DayRow row) => store.SaveAsync(_day!, row.Status == ItemStatus.Approved
        ? _day!.UndoDone(row.Item.ChoreId)
        : _day!.MarkDone(row.Item.ChoreId, parent.Id, clock.GetLocalNow()));

    public Task ToggleExcusedAsync() => store.SaveAsync(_day!, _day! with { Excused = !_day!.Excused });

    private void Refresh()
    {
        if (_day is null || _names is null)
        {
            return;
        }

        Status = _day switch
        {
            { Excused: true } => "Excused",
            { Items.Count: 0 } => "Nothing to do",
            { IsCleared: true } => "Cleared",
            _ => "Not cleared",
        };
        Chores = [.. _day.Items.OrderBy(i => Order(i.Status)).Select(i => new DayRow(i, Describe(i), ActionFor(i)))];
        CanExcuse = _day.Items.Count > 0;
        ExcuseDetail = _day.Excused ? "This day doesn't count." : $"Sick day or trip. It won't count against {kid.Name}.";
        ExcuseAction = _day.Excused ? "Undo" : "Excuse";
    }

    // What needs a parent comes first.
    private static int Order(ItemStatus status) => status switch
    {
        ItemStatus.Waiting => 0,
        ItemStatus.SentBack => 1,
        ItemStatus.ToDo => 2,
        _ => 3,
    };

    private static string? ActionFor(DayItem item) => item switch
    {
        { Status: ItemStatus.Waiting } => "Review",
        { Status: ItemStatus.Approved, SentAt: null } => "Undo",
        { Status: ItemStatus.Approved } => null,
        _ => "Mark done",
    };

    private string Describe(DayItem item)
    {
        var sent = $"Sent {ChoreRow.Clock(item.SentAt)}{(item.IsLate ? ", late" : "")}";
        return item switch
        {
            { Status: ItemStatus.Waiting } => sent,
            { Status: ItemStatus.SentBack } => $"Sent back {ChoreRow.Clock(item.DecidedAt)} by {NameOf(item.DecidedBy)}: {item.Note}",
            { Status: ItemStatus.Approved, SentAt: null } => $"Marked done {ChoreRow.Clock(item.DecidedAt)} by {NameOf(item.DecidedBy)}",
            { Status: ItemStatus.Approved } => $"{sent}, approved {ChoreRow.Clock(item.DecidedAt)} by {NameOf(item.DecidedBy)}",
            _ when date < DateOnly.FromDateTime(clock.GetLocalNow().DateTime) => "Missed",
            { Deadline: { } deadline } => $"Due by {ChoreRow.Clock(deadline)}",
            _ => "Not started",
        };
    }

    private string NameOf(string? id) => id == parent.Id ? "you" : _names!.GetValueOrDefault(id ?? "", "a parent");
}
