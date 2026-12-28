using Chores.Core.Model;
using static Chores.Core.Tests.TestData;

namespace Chores.Core.Tests;

public class ChoreTests
{
    [Fact]
    public void Every_weekday_maps_to_its_own_day()
    {
        // 2027-01-11 is a Monday.
        Weekdays[] days = [Weekdays.Monday, Weekdays.Tuesday, Weekdays.Wednesday, Weekdays.Thursday, Weekdays.Friday, Weekdays.Saturday, Weekdays.Sunday];
        var monday = new DateOnly(2027, 1, 11);

        for (var chore = 0; chore < 7; chore++)
        {
            for (var day = 0; day < 7; day++)
            {
                Assert.Equal(chore == day, (Music with { Days = days[chore] }).IsDueOn(monday.AddDays(day)));
            }
        }
    }

    [Fact]
    public void One_time_chore_is_due_only_on_its_date()
    {
        var chore = Music with { OnlyOn = Today, Days = Weekdays.EveryDay };

        Assert.True(chore.IsDueOn(Today));
        Assert.False(chore.IsDueOn(Today.AddDays(1)));
    }

    [Fact]
    public void Paused_chore_is_never_due() => Assert.False((Music with { Paused = true }).IsDueOn(Today));
}
