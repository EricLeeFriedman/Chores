using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.Core.Tests;

internal static class TestData
{
    /// <summary>A Thursday.</summary>
    public static readonly DateOnly Today = new(2027, 1, 14);

    public static readonly Chore Shoes = new() { Id = "shoes", KidId = "kid", Name = "Shoes", Days = Weekdays.SchoolDays, NeedsPhoto = true };
    public static readonly Chore Music = new() { Id = "music", KidId = "kid", Name = "Music", Days = Weekdays.SchoolDays };
    public static readonly Chore Homework = new() { Id = "homework", KidId = "kid", Name = "Homework", Days = Weekdays.SchoolDays, Deadline = new(19, 0) };

    public static DateTimeOffset At(int hour, int minute = 0, int dayOffset = 0) =>
        new(Today.AddDays(dayOffset).ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(-5));

    public static KidDay Day(params Chore[] chores) => KidDay.Create("kid", Today, chores);

    public static DayItem Item(this KidDay day, Chore chore) => day.Items.Single(i => i.ChoreId == chore.Id);
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("Test", now.Offset, "Test", "Test");

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
}

/// <summary>Holds queued work until the test runs it, like a busy UI thread.</summary>
internal sealed class QueuedUi : IUiThread
{
    private readonly Queue<Action> _queue = new();

    public void Post(Action action) => _queue.Enqueue(action);

    public void Run()
    {
        while (_queue.TryDequeue(out var action))
        {
            action();
        }
    }
}
