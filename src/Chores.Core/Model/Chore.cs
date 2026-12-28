namespace Chores.Core.Model;

[Flags]
public enum Weekdays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
    SchoolDays = Monday | Tuesday | Wednesday | Thursday | Friday,
    EveryDay = SchoolDays | Saturday | Sunday,
}

/// <summary>A task a parent has set up for one kid.</summary>
public sealed record Chore
{
    public required string Id { get; init; }
    public required string KidId { get; init; }
    public required string Name { get; init; }

    /// <summary>The weekdays it repeats on. Ignored when <see cref="OnlyOn"/> is set.</summary>
    public Weekdays Days { get; init; }

    /// <summary>Set for a one-time chore.</summary>
    public DateOnly? OnlyOn { get; init; }

    public bool NeedsPhoto { get; init; }

    /// <summary>Sending after this time still counts, but is flagged late.</summary>
    public TimeOnly? Deadline { get; init; }

    public bool Paused { get; init; }

    /// <summary>Ids of photos that show what done looks like.</summary>
    public IReadOnlyList<string> Examples { get; init; } = [];

    public bool IsDueOn(DateOnly date)
    {
        if (Paused)
        {
            return false;
        }

        return OnlyOn is { } only ? only == date : Days.HasFlag(ToWeekday(date.DayOfWeek));
    }

    private static Weekdays ToWeekday(DayOfWeek day) =>
        day == DayOfWeek.Sunday ? Weekdays.Sunday : (Weekdays)(1 << ((int)day - 1));
}
