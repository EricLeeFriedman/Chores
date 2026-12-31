using Chores.Core.Model;

namespace Chores.Core.Data;

/// <summary>A made-up family to look around with, without joining a real one. Nothing in it is saved.</summary>
public sealed class SampleFamily
{
    private const int PastDays = 14;

    public SampleFamily(TimeProvider clock)
    {
        List<Chore> chores =
        [
            new() { Id = "alex-bed", KidId = Kid.Id, Name = "Make your bed", Days = Weekdays.EveryDay },
            new() { Id = "alex-dishes", KidId = Kid.Id, Name = "Put away the dishes", Days = Weekdays.EveryDay, NeedsPhoto = true },
            new() { Id = "alex-homework", KidId = Kid.Id, Name = "Finish homework", Days = Weekdays.EveryDay, Deadline = new(19, 0) },
            new() { Id = "robin-toys", KidId = "robin", Name = "Tidy up toys", Days = Weekdays.EveryDay },
            new() { Id = "robin-plants", KidId = "robin", Name = "Water the plants", Days = Weekdays.EveryDay },
        ];
        var store = new MemoryFamilyStore(clock);
        store.Put(Parent, Kid, new Person("robin", "Robin", Role.Kid));
        store.Put(chores);

        var now = clock.GetLocalNow();
        var today = DateOnly.FromDateTime(now.DateTime);
        store.Put(KidDay.Create(Kid.Id, today, chores).Send("alex-bed", now));
        store.Put(KidDay.Create("robin", today, chores).MarkDone("robin-toys", Parent.Id, now));

        for (var daysAgo = 1; daysAgo <= PastDays; daysAgo++)
        {
            var then = now.AddDays(-daysAgo);
            var date = today.AddDays(-daysAgo);
            foreach (var kidId in new[] { Kid.Id, "robin" })
            {
                var missed = daysAgo == 4 ? "alex-homework" : null;
                store.Put(chores.Where(c => c.KidId == kidId && c.Id != missed)
                    .Aggregate(KidDay.Create(kidId, date, chores), (day, chore) => day.MarkDone(chore.Id, Parent.Id, then)));
            }
        }

        Store = store;
    }

    public static Person Parent { get; } = new("sam", "Sam", Role.Parent);

    public static Person Kid { get; } = new("alex", "Alex", Role.Kid);

    public IFamilyStore Store { get; }

    public IPhotoStore Photos { get; } = new MemoryPhotoStore();
}
