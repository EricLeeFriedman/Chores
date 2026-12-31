using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.Core.Tests;

/// <summary>A made-up family that can lose its connection.</summary>
internal sealed class FakeFamilyStore : MemoryFamilyStore
{
    /// <summary>Maya starts with one chore in each state, and Josie with one waiting.</summary>
    public FakeFamilyStore(TimeProvider clock)
        : base(clock)
    {
        List<Chore> chores =
        [
            new() { Id = "maya-lunch", KidId = "maya", Name = "Unpack lunch", Days = Weekdays.EveryDay },
            new() { Id = "maya-shoes", KidId = "maya", Name = "Put shoes on the shoe rack", Days = Weekdays.EveryDay, NeedsPhoto = true },
            new() { Id = "maya-music", KidId = "maya", Name = "Practice musical instrument", Days = Weekdays.EveryDay },
            new() { Id = "maya-homework", KidId = "maya", Name = "Finish homework", Days = Weekdays.EveryDay },
            new() { Id = "josie-music", KidId = "josie", Name = "Practice musical instrument", Days = Weekdays.EveryDay },
        ];
        Put(new Person("maya", "Maya", Role.Kid), new Person("josie", "Josie", Role.Kid), new Person("dad", "Dad", Role.Parent));
        Put(chores);

        var now = clock.GetLocalNow();
        var today = DateOnly.FromDateTime(now.DateTime);
        Put(KidDay.Create("maya", today, chores)
            .Send("maya-lunch", now)
            .Approve("maya-lunch", "dad", now)
            .Send("maya-shoes", now, "sample")
            .SendBack("maya-shoes", "dad", "One shoe is on the floor", now));
        Put(KidDay.Create("josie", today, chores).Send("josie-music", now));
    }

    /// <summary>Makes what needs the server fail, like a lost connection.</summary>
    public bool IsOffline { get; set; }

    public override Task<string> CreateJoinCodeAsync(string personId) => IsOffline
        ? Task.FromException<string>(new IOException("No connection"))
        : Task.FromResult($"code for {personId}");

    public override Task<Score> ScoreAllTimeAsync(string kidId, DateOnly today) => IsOffline
        ? Task.FromException<Score>(new IOException("No connection"))
        : base.ScoreAllTimeAsync(kidId, today);
}
