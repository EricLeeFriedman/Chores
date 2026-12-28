using System.Globalization;
using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chores.Core.ViewModels;

/// <summary>A chore waiting for a parent to decide.</summary>
public sealed record WaitingRow(
    string KidId, DateOnly Date, string ChoreId, string ChoreName, string Detail, string? PhotoId, IReadOnlyList<string> Examples);

/// <summary>One kid's day at a glance.</summary>
public sealed record KidCard(string KidId, string Name, string Status, string Detail, bool IsCleared);

/// <summary>Everything waiting for a parent, and how each kid is doing today.</summary>
public sealed partial class ParentHomeViewModel(IFamilyStore store, IPhotoStore photos, IUiThread ui, TimeProvider clock) : ObservableObject
{
    /// <summary>Photos are kept this long, so nothing older can still be reviewed.</summary>
    private const int ReviewDays = 14;

    // Null until first reported, so nobody looks cleared just because their day hasn't loaded.
    private IReadOnlyList<Person>? _kids;
    private IReadOnlyList<KidDay>? _days;
    private Person? _parent;
    private IDisposable? _peopleWatch;
    private IDisposable? _daysWatch;
    private int _showing;

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaiting))]
    public partial IReadOnlyList<WaitingRow> Waiting { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<KidCard> Kids { get; private set; } = [];

    public bool HasWaiting => Waiting.Count > 0;

    /// <summary>Call each time the screen appears, so a new day shows new cards.</summary>
    public void Show(Person parent)
    {
        Hide();
        _parent = parent;

        var today = Today;
        var showing = _showing;
        _peopleWatch = store.WatchPeople(people => Update(() => _kids = [.. people.Where(p => p.Role == Role.Kid).OrderBy(p => p.Name)]));
        _daysWatch = store.WatchDays(null, today.AddDays(-ReviewDays), today, days => Update(() => _days = days));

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
        _daysWatch?.Dispose();
    }

    [RelayCommand]
    private Task ApproveAsync(WaitingRow row) =>
        DecideAsync(row, (day, parent, now) => day.Approve(row.ChoreId, parent, now));

    public Task SendBackAsync(WaitingRow row, string note) =>
        DecideAsync(row, (day, parent, now) => day.SendBack(row.ChoreId, parent, note, now));

    /// <summary>The photo sent with a chore, or null if there is none or it has been deleted.</summary>
    public Task<byte[]?> FindPhotoAsync(WaitingRow row) =>
        row.PhotoId is { } id ? photos.FindAsync(row.KidId, id) : Task.FromResult<byte[]?>(null);

    public Task<byte[]?> FindExampleAsync(string photoId) => photos.FindExampleAsync(photoId);

    private async Task DecideAsync(WaitingRow row, Func<KidDay, string, DateTimeOffset, KidDay> decide)
    {
        if (_parent is { } parent && Find(row.KidId, row.Date) is { } day)
        {
            await store.SaveAsync(day, decide(day, parent.Id, clock.GetLocalNow()));
        }
    }

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private KidDay? Find(string kidId, DateOnly date) => _days?.FirstOrDefault(d => d.KidId == kidId && d.Date == date);

    private void Refresh()
    {
        if (_kids is null || _days is null)
        {
            return;
        }

        var today = Today;
        var names = _kids.ToDictionary(k => k.Id, k => k.Name);

        Title = today.ToString("dddd", CultureInfo.InvariantCulture);
        Waiting =
        [
            .. from day in _days
               where names.ContainsKey(day.KidId)
               from item in day.Items
               where item.Status == ItemStatus.Waiting
               orderby item.SentAt
               select new WaitingRow(day.KidId, day.Date, item.ChoreId, item.Name, Describe(names[day.KidId], day, item, today), item.PhotoId, item.Examples),
        ];
        Kids =
        [
            .. from kid in _kids
               select ToCard(kid, Find(kid.Id, today) ?? new KidDay { KidId = kid.Id, Date = today }),
        ];
    }

    private static string Describe(string kid, KidDay day, DayItem item, DateOnly today)
    {
        var date = day.Date == today ? "" : $"{day.Date.ToString("ddd", CultureInfo.InvariantCulture)} ";
        var late = item.IsLate ? ", late" : "";
        var photo = item.PhotoId is null ? ", no photo" : "";
        return $"{kid}, {date}{ChoreRow.Clock(item.SentAt)}{late}{photo}";
    }

    private static KidCard ToCard(Person kid, KidDay day)
    {
        var waiting = day.Items.Count(i => i.Status == ItemStatus.Waiting);
        var left = day.Items.Count - day.ApprovedCount - waiting;

        var detail = day switch
        {
            { Excused: true } => "Excused today",
            { Items.Count: 0 } => "Nothing to do today",
            _ => string.Join(", ", Parts()),
        };

        return new KidCard(kid.Id, kid.Name, day.IsCleared ? "Cleared" : "Not cleared", detail, day.IsCleared);

        IEnumerable<string> Parts()
        {
            yield return $"{day.ApprovedCount} approved";
            if (waiting > 0)
            {
                yield return $"{waiting} waiting";
            }

            if (left > 0)
            {
                yield return $"{left} to do";
            }
        }
    }
}
