using System.Globalization;
using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>How one day went.</summary>
public sealed record HistoryRow(KidDay Day, string Name, string Detail, ItemStatus Status);

/// <summary>A kid's week and scores. Kids see their own, and parents pick a kid.</summary>
public sealed partial class HistoryViewModel(
    IFamilyStore store, IPhotoStore photos, IUiThread ui, TimeProvider clock, Person viewer) : ObservableObject
{
    private const string NoScore = "–";

    private readonly Choice _thisWeek = new("This week") { IsOn = true };
    private readonly Choice _lastWeek = new("Last week");
    private IReadOnlyList<Person> _kids = [];
    private IReadOnlyList<KidDay>? _days;
    private Person? _kid;
    private IReadOnlyDictionary<string, string> _privileges = new Dictionary<string, string>();
    private IDisposable? _peopleWatch;
    private IDisposable? _privilegesWatch;
    private IDisposable? _daysWatch;
    private int _showing;

    public string Title => IsParent ? "History" : "My score";

    public bool IsParent => viewer.Role == Role.Parent;

    [ObservableProperty]
    public partial IReadOnlyList<Choice> KidChoices { get; private set; } = [];

    public IReadOnlyList<Choice> Weeks => [_thisWeek, _lastWeek];

    [ObservableProperty]
    public partial string Week { get; private set; } = "";

    [ObservableProperty]
    public partial string WeekDetail { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<HistoryRow> Days { get; private set; } = [];

    /// <summary>The score over the last 30 days, which decides what is unlocked.</summary>
    [ObservableProperty]
    public partial string Month { get; private set; } = "";

    [ObservableProperty]
    public partial double MonthFraction { get; private set; }

    [ObservableProperty]
    public partial string MonthDetail { get; private set; } = "";

    [ObservableProperty]
    public partial string AllTime { get; private set; } = "";

    [ObservableProperty]
    public partial string PrivilegesTitle { get; private set; } = "";

    /// <summary>What a high score unlocks for this kid, in a parent's own words.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrivilegesDetail))]
    public partial string Privileges { get; private set; } = "";

    public string PrivilegesDetail => Privileges.Length > 0 ? Privileges : "Tap to write what a high score unlocks";

    [ObservableProperty]
    public partial bool IsUnlocked { get; private set; }

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    /// <summary>Call each time the screen appears, so a new day counts.</summary>
    public void Show()
    {
        Hide();
        if (!IsParent)
        {
            Select(viewer);
            return;
        }

        var showing = _showing;
        _peopleWatch = store.WatchPeople(people => Update(() =>
        {
            _kids = [.. people.Where(p => p.Role == Role.Kid).OrderBy(p => p.Name)];
            KidChoices = [.. _kids.Select(k => new Choice(k.Name))];
            Select(_kids.FirstOrDefault(k => k.Id == _kid?.Id) ?? _kids.FirstOrDefault());
        }));
        _privilegesWatch = store.WatchPrivileges(privileges => Update(() =>
        {
            _privileges = privileges;
            Refresh();
        }));

        void Update(Action update) => ui.Post(() =>
        {
            // Skip anything still queued from before the screen was hidden.
            if (showing == _showing)
            {
                update();
            }
        });
    }

    public void Hide()
    {
        _showing++;
        _peopleWatch?.Dispose();
        _privilegesWatch?.Dispose();
        _daysWatch?.Dispose();
    }

    public void PickKid(Choice kid) => Select(_kids[KidChoices.ToList().IndexOf(kid)]);

    public void PickWeek(Choice week)
    {
        _thisWeek.IsOn = week == _thisWeek;
        _lastWeek.IsOn = week == _lastWeek;
        Refresh();
    }

    /// <summary>For a parent to look closer at a day.</summary>
    public ParentDayViewModel Open(HistoryRow row) => new(store, photos, ui, clock, viewer, _kid!, row.Day.Date);

    public Task SavePrivilegesAsync(string privileges) => store.SavePrivilegesAsync(_kid!.Id, privileges);

    private void Select(Person? kid)
    {
        foreach (var (choice, person) in KidChoices.Zip(_kids))
        {
            choice.IsOn = person == kid;
        }

        if (kid?.Id != _kid?.Id)
        {
            // Never show one kid's numbers under another kid's name.
            _days = null;
            Days = [];
            Week = WeekDetail = Month = MonthDetail = AllTime = PrivilegesTitle = Privileges = "";
            IsUnlocked = false;
            MonthFraction = 0;
        }

        _kid = kid;
        _daysWatch?.Dispose();
        if (kid is null)
        {
            return;
        }

        var today = Today;
        var showing = _showing;
        _daysWatch = store.WatchDays(kid.Id, today.AddDays(-Score.UnlockWindowDays), today, days => Update(() =>
        {
            _days = days;
            Refresh();
        }));
        _ = CountAllTimeAsync();

        async Task CountAllTimeAsync()
        {
            string score;
            try
            {
                score = Describe(await store.ScoreAllTimeAsync(kid.Id, today));
            }
            catch (Exception)
            {
                // Counting happens on the server, so it needs a connection. The rest of the screen doesn't.
                score = NoScore;
            }

            Update(() => AllTime = score);
        }

        void Update(Action update) => ui.Post(() =>
        {
            if (showing == _showing && kid.Id == _kid?.Id)
            {
                update();
            }
        });
    }

    private void Refresh()
    {
        if (_days is null)
        {
            return;
        }

        var today = Today;
        var monday = Score.MondayOf(today).AddDays(_lastWeek.IsOn ? -7 : 0);
        var week = Score.OfWeek(_days, monday, today);
        var month = Score.OfUnlockWindow(_days, today);

        Week = week.Total == 0 ? "" : Describe(week);
        WeekDetail = week.Total == 0 ? "Nothing has counted yet" : $"{week.Done} of {week.Total}{(_thisWeek.IsOn ? ", through yesterday" : "")}";
        Days =
        [
            .. from day in _days
               where day.Date >= monday && day.Date < monday.AddDays(7) && day.Items.Count > 0
               orderby day.Date
               select new HistoryRow(day, day.Date == today ? "Today" : day.Date.ToString("dddd", CultureInfo.InvariantCulture), Describe(day), ToStatus(day, today)),
        ];
        Month = Describe(month);
        MonthFraction = month.Total == 0 ? 0 : (double)month.Done / month.Total;
        IsUnlocked = month.IsUnlocked;
        PrivilegesTitle = IsUnlocked ? "Unlocked" : $"Locked until {Score.UnlockPercent}%";
        Privileges = _privileges.GetValueOrDefault(_kid!.Id, "");
        MonthDetail = month switch
        {
            { Percent: null } => "Nothing has counted yet",
            { IsUnlocked: true } => $"On or above the {Score.UnlockPercent}% line",
            { Percent: { } percent } => $"{Score.UnlockPercent - percent} below the {Score.UnlockPercent}% line",
        };
    }

    private static string Describe(Score score) => score.Percent is { } percent ? $"{percent}%" : NoScore;

    private static string Describe(KidDay day)
    {
        return day.Excused ? "Excused, so it doesn't count" : string.Join(", ", Parts());

        IEnumerable<string> Parts()
        {
            yield return $"{day.ApprovedCount} of {day.Items.Count} approved";
            if (day.Items.Count(i => i.Status == ItemStatus.Waiting) is > 0 and var waiting)
            {
                yield return $"{waiting} waiting";
            }

            if (day.Items.Count(i => i.IsLate) is > 0 and var late)
            {
                yield return $"{late} late";
            }
        }
    }

    private static ItemStatus ToStatus(KidDay day, DateOnly today)
    {
        if (day.IsCleared)
        {
            return ItemStatus.Approved;
        }

        // Until midnight, nothing is missed yet.
        var missed = day.Date < today && day.Items.Any(i => i.Status is ItemStatus.ToDo or ItemStatus.SentBack);
        return missed ? ItemStatus.SentBack
            : day.Items.Any(i => i.Status == ItemStatus.Waiting) ? ItemStatus.Waiting
            : ItemStatus.ToDo;
    }
}
