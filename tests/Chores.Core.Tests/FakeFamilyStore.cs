using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.Core.Tests;

/// <summary>A made-up family held in memory.</summary>
internal sealed class FakeFamilyStore : IFamilyStore
{
    private readonly List<Person> _people =
    [
        new("maya", "Maya", Role.Kid),
        new("josie", "Josie", Role.Kid),
        new("dad", "Dad", Role.Parent),
    ];

    private readonly Dictionary<(string KidId, DateOnly Date), KidDay> _days = [];
    private readonly Dictionary<string, string> _privileges = [];
    private readonly List<Action> _watches = [];
    private readonly List<Chore> _chores;

    /// <summary>Maya starts with one chore in each state, and Josie with one waiting.</summary>
    public FakeFamilyStore(DateTimeOffset now)
    {
        List<Chore> chores = _chores =
        [
            new() { Id = "maya-lunch", KidId = "maya", Name = "Unpack lunch", Days = Weekdays.EveryDay },
            new() { Id = "maya-shoes", KidId = "maya", Name = "Put shoes on the shoe rack", Days = Weekdays.EveryDay, NeedsPhoto = true },
            new() { Id = "maya-music", KidId = "maya", Name = "Practice musical instrument", Days = Weekdays.EveryDay },
            new() { Id = "maya-homework", KidId = "maya", Name = "Finish homework", Days = Weekdays.EveryDay },
            new() { Id = "josie-music", KidId = "josie", Name = "Practice musical instrument", Days = Weekdays.EveryDay },
        ];
        var today = DateOnly.FromDateTime(now.DateTime);

        Put(KidDay.Create("maya", today, chores)
            .Send("maya-lunch", now)
            .Approve("maya-lunch", "dad", now)
            .Send("maya-shoes", now, "sample")
            .SendBack("maya-shoes", "dad", "One shoe is on the floor", now));
        Put(KidDay.Create("josie", today, chores).Send("josie-music", now));
    }

    public int WatchCount => _watches.Count;

    public IDisposable WatchPeople(Action<IReadOnlyList<Person>> changed) => Watch(() => changed([.. _people]));

    public Task SaveAsync(Person person)
    {
        _people.RemoveAll(p => p.Id == person.Id);
        _people.Add(person);
        return ReportAsync();
    }

    public Task<string> CreateJoinCodeAsync(string personId) => IsOffline
        ? Task.FromException<string>(new IOException("No connection"))
        : Task.FromResult($"code for {personId}");

    public Task RemovePersonAsync(string personId)
    {
        _people.RemoveAll(p => p.Id == personId);
        return ReportAsync();
    }

    public IDisposable WatchDays(string? kidId, DateOnly from, DateOnly to, Action<IReadOnlyList<KidDay>> changed) =>
        Watch(() => changed([.. _days.Values.Where(d => (kidId is null || d.KidId == kidId) && d.Date >= from && d.Date <= to)]));

    /// <summary>Makes counting fail, like a lost connection.</summary>
    public bool IsOffline { get; set; }

    public Task<Score> ScoreAllTimeAsync(string kidId, DateOnly today) => IsOffline
        ? Task.FromException<Score>(new IOException("No connection"))
        : Task.FromResult(Score.Of(_days.Values.Where(d => d.KidId == kidId), today));

    public Task SaveAsync(KidDay before, KidDay after)
    {
        Put(after);
        return ReportAsync();
    }

    public IDisposable WatchChores(Action<IReadOnlyList<Chore>> changed) => Watch(() => changed([.. _chores]));

    public IDisposable WatchPrivileges(Action<IReadOnlyDictionary<string, string>> changed) =>
        Watch(() => changed(new Dictionary<string, string>(_privileges)));

    public Task SavePrivilegesAsync(string kidId, string privileges)
    {
        _privileges[kidId] = privileges;
        return ReportAsync();
    }

    public Task SaveAsync(Chore chore)
    {
        _chores.RemoveAll(c => c.Id == chore.Id);
        _chores.Add(chore);
        return ReportAsync();
    }

    public Task RemoveChoreAsync(string choreId)
    {
        _chores.RemoveAll(c => c.Id == choreId);
        return ReportAsync();
    }

    private Task ReportAsync()
    {
        foreach (var report in _watches.ToList())
        {
            report();
        }

        return Task.CompletedTask;
    }

    public void Put(KidDay day) => _days[(day.KidId, day.Date)] = day;

    private Watcher Watch(Action report)
    {
        _watches.Add(report);
        report();
        return new Watcher(() => _watches.Remove(report));
    }

    private sealed class Watcher(Action stop) : IDisposable
    {
        public void Dispose() => stop();
    }
}
