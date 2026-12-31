using Chores.Core.Model;

namespace Chores.Core.Data;

/// <summary>A family that only exists in memory, for looking around in the app and for tests.</summary>
public class MemoryFamilyStore(TimeProvider clock) : IFamilyStore
{
    private readonly List<Person> _people = [];
    private readonly List<Chore> _chores = [];
    private readonly Dictionary<(string KidId, DateOnly Date), KidDay> _days = [];
    private readonly Dictionary<string, string> _privileges = [];
    private readonly List<Action> _watches = [];

    public int WatchCount => _watches.Count;

    public void Put(params IEnumerable<Person> people) => _people.AddRange(people);

    public void Put(params IEnumerable<Chore> chores) => _chores.AddRange(chores);

    public void Put(KidDay day) => _days[(day.KidId, day.Date)] = day;

    public IDisposable WatchPeople(Action<IReadOnlyList<Person>> changed) => Watch(() => changed([.. _people]));

    public Task SaveAsync(Person person)
    {
        _people.RemoveAll(p => p.Id == person.Id);
        _people.Add(person);
        return ReportAsync();
    }

    public virtual Task<string> CreateJoinCodeAsync(string personId) => Task.FromResult(JoinCode.Create());

    public Task RemovePersonAsync(string personId)
    {
        _people.RemoveAll(p => p.Id == personId);
        return ReportAsync();
    }

    public IDisposable WatchDays(string? kidId, DateOnly from, DateOnly to, Action<IReadOnlyList<KidDay>> changed) =>
        Watch(() => changed([.. _days.Values.Where(d => (kidId is null || d.KidId == kidId) && d.Date >= from && d.Date <= to)]));

    public virtual Task<Score> ScoreAllTimeAsync(string kidId, DateOnly today) =>
        Task.FromResult(Score.Of(_days.Values.Where(d => d.KidId == kidId), today));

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
        UpdateToday(chore.KidId);
        return ReportAsync();
    }

    public Task RemoveChoreAsync(string choreId)
    {
        var kids = _chores.Where(c => c.Id == choreId).Select(c => c.KidId).ToList();
        _chores.RemoveAll(c => c.Id == choreId);
        kids.ForEach(UpdateToday);
        return ReportAsync();
    }

    private void UpdateToday(string kidId)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        Put((_days.GetValueOrDefault((kidId, today)) ?? new KidDay { KidId = kidId, Date = today }).WithChores(_chores));
    }

    private Task ReportAsync()
    {
        foreach (var report in _watches.ToList())
        {
            report();
        }

        return Task.CompletedTask;
    }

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
