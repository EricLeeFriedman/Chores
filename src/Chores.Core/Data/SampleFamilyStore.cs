using Chores.Core.Model;

namespace Chores.Core.Data;

/// <summary>
/// A made-up family held in memory, for trying the app before it is connected to a real backend.
/// Everything resets when the app closes.
/// </summary>
public sealed class SampleFamilyStore : IFamilyStore
{
    private static readonly Person[] People =
    [
        new("sam", "Sam", Role.Kid),
        new("maya", "Maya", Role.Kid),
        new("josie", "Josie", Role.Kid),
        new("dad", "Dad", Role.Parent),
        new("mom", "Mom", Role.Parent),
    ];

    private readonly Lock _gate = new();
    private readonly Dictionary<(string KidId, DateOnly Date), KidDay> _days = [];
    private readonly IReadOnlyList<Chore> _chores = CreateChores();

    public SampleFamilyStore(TimeProvider clock)
    {
        var now = clock.GetLocalNow();
        var today = DateOnly.FromDateTime(now.DateTime);

        // One of each state, so every kind of row can be seen right away.
        var maya = KidDay.Create("maya", today, _chores)
            .Send("maya-lunch", now, "sample")
            .Approve("maya-lunch", "dad", now)
            .Send("maya-shoes", now, "sample")
            .SendBack("maya-shoes", "dad", "One shoe is on the floor", now);
        var josie = KidDay.Create("josie", today, _chores).Send("josie-music", now);

        _days[("maya", today)] = maya;
        _days[("josie", today)] = josie;
    }

    public event Action<KidDay>? DayChanged;

    public Task<IReadOnlyList<Person>> GetPeopleAsync(CancellationToken cancel = default) =>
        Task.FromResult<IReadOnlyList<Person>>(People);

    public Task<IReadOnlyList<KidDay>> GetDaysAsync(string kidId, DateOnly from, DateOnly to, CancellationToken cancel = default) =>
        Task.Run<IReadOnlyList<KidDay>>(
            () =>
            {
                lock (_gate)
                {
                    var days = new List<KidDay>();
                    for (var date = from; date <= to; date = date.AddDays(1))
                    {
                        days.Add(GetDay(kidId, date));
                    }

                    return days;
                }
            },
            cancel);

    public Task<KidDay> UpdateDayAsync(string kidId, DateOnly date, Func<KidDay, KidDay> change, CancellationToken cancel = default) =>
        Task.Run(
            () =>
            {
                KidDay before;
                KidDay after;
                lock (_gate)
                {
                    before = GetDay(kidId, date);
                    after = change(before);
                    _days[(kidId, date)] = after;
                }

                if (!ReferenceEquals(before, after))
                {
                    DayChanged?.Invoke(after);
                }

                return after;
            },
            cancel);

    private KidDay GetDay(string kidId, DateOnly date) =>
        _days.TryGetValue((kidId, date), out var day) ? day : KidDay.Create(kidId, date, _chores);

    private static List<Chore> CreateChores()
    {
        Chore Make(string kid, string id, string name, bool photo, TimeOnly? deadline = null) => new()
        {
            Id = $"{kid}-{id}",
            KidId = kid,
            Name = name,
            Days = Weekdays.EveryDay,
            NeedsPhoto = photo,
            Deadline = deadline,
        };

        return
        [
            Make("sam", "lunch", "Unpack lunch", photo: true),
            Make("sam", "music", "Practice musical instrument", photo: false),
            Make("maya", "lunch", "Unpack lunch", photo: true),
            Make("maya", "shoes", "Put shoes on the shoe rack", photo: true),
            Make("maya", "music", "Practice musical instrument", photo: false),
            Make("maya", "homework", "Finish homework", photo: false, new TimeOnly(19, 0)),
            Make("josie", "backpack", "Hang up backpack", photo: true),
            Make("josie", "music", "Practice musical instrument", photo: false),
        ];
    }
}
