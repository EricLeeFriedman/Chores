using Chores.Core.Model;
using static Chores.Core.Tests.TestData;

namespace Chores.Core.Tests;

public class ScoreTests
{
    private static KidDay Past(int daysAgo, params ItemStatus[] statuses) => new()
    {
        KidId = "kid",
        Date = Today.AddDays(-daysAgo),
        Items = [.. statuses.Select((s, i) => new DayItem { ChoreId = $"{i}", Name = $"{i}", Status = s })],
    };

    [Fact]
    public void Unfinished_and_sent_back_chores_count_as_missed() =>
        Assert.Equal(new Score(1, 3), Score.Of([Past(1, ItemStatus.Approved, ItemStatus.ToDo, ItemStatus.SentBack)], Today));

    [Fact]
    public void Waiting_chores_do_not_count_until_decided() =>
        Assert.Equal(new Score(1, 1), Score.Of([Past(1, ItemStatus.Approved, ItemStatus.Waiting)], Today));

    [Fact]
    public void Today_does_not_count_yet() =>
        Assert.Null(Score.Of([Past(0, ItemStatus.ToDo)], Today).Percent);

    [Fact]
    public void Excused_days_are_left_out() =>
        Assert.Equal(new Score(0, 0), Score.Of([Past(1, ItemStatus.ToDo) with { Excused = true }], Today));

    [Theory]
    [InlineData(9, 10, true)]
    [InlineData(899, 1000, false)]
    [InlineData(0, 0, false)]
    public void Unlocks_at_ninety_percent_without_rounding_up(int done, int total, bool unlocked) =>
        Assert.Equal(unlocked, new Score(done, total).IsUnlocked);

    [Fact]
    public void Week_starts_on_monday()
    {
        // Today is Thursday: three days ago is Monday, four days ago is Sunday.
        KidDay[] days = [Past(4, ItemStatus.ToDo), Past(3, ItemStatus.Approved)];

        Assert.Equal(new Score(1, 1), Score.OfWeek(days, Score.MondayOf(Today), Today));
        Assert.Equal(new Score(0, 1), Score.OfWeek(days, Score.MondayOf(Today).AddDays(-7), Today));
    }

    [Fact]
    public void Unlock_window_is_the_last_thirty_days()
    {
        KidDay[] days = [Past(31, ItemStatus.ToDo), Past(30, ItemStatus.Approved)];

        Assert.Equal(new Score(1, 1), Score.OfUnlockWindow(days, Today));
    }
}
