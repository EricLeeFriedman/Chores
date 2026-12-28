using Chores.Core.Model;
using static Chores.Core.Tests.TestData;

namespace Chores.Core.Tests;

public class KidDayTests
{
    [Fact]
    public void Kid_is_cleared_only_when_everything_is_approved()
    {
        var day = Day(Shoes, Music).Send("shoes", At(15), "photo").Send("music", At(16));
        Assert.False(day.IsCleared);

        day = day.Approve("shoes", "mom", At(17));
        Assert.False(day.IsCleared);

        Assert.True(day.Approve("music", "dad", At(17)).IsCleared);
    }

    [Fact]
    public void Photo_chore_cannot_be_sent_without_a_photo() =>
        Assert.Equal(ItemStatus.ToDo, Day(Shoes).Send("shoes", At(15)).Item(Shoes).Status);

    [Fact]
    public void Kid_cannot_send_after_midnight() =>
        Assert.Equal(ItemStatus.ToDo, Day(Music).Send("music", At(0, 0, dayOffset: 1)).Item(Music).Status);

    [Fact]
    public void Parent_can_approve_the_next_morning() =>
        Assert.True(Day(Music).Send("music", At(20, 55)).Approve("music", "dad", At(7, 0, dayOffset: 1)).IsCleared);

    [Fact]
    public void Sent_back_chore_keeps_the_note_and_can_be_sent_again()
    {
        var day = Day(Shoes).Send("shoes", At(15), "first").SendBack("shoes", "dad", "One shoe is on the floor", At(16));
        Assert.Equal(ItemStatus.SentBack, day.Item(Shoes).Status);
        Assert.Equal("One shoe is on the floor", day.Item(Shoes).Note);

        var again = day.Send("shoes", At(17), "second").Item(Shoes);
        Assert.Equal(ItemStatus.Waiting, again.Status);
        Assert.Equal("second", again.PhotoId);
        Assert.Null(again.Note);
    }

    [Fact]
    public void First_parent_to_decide_settles_it()
    {
        var day = Day(Music).Send("music", At(15)).Approve("music", "mom", At(16));

        Assert.Same(day, day.SendBack("music", "dad", "Again please", At(17)));
        Assert.Same(day, day.Approve("music", "dad", At(17)));
    }

    [Fact]
    public void Nothing_can_be_approved_before_it_is_sent() =>
        Assert.False(Day(Music).Approve("music", "dad", At(15)).IsCleared);

    [Fact]
    public void Parent_can_mark_a_chore_done_without_it_being_sent()
    {
        var item = Day(Shoes).MarkDone("shoes", "mom", At(15)).Item(Shoes);

        Assert.Equal(ItemStatus.Approved, item.Status);
        Assert.Equal("mom", item.DecidedBy);
    }

    [Theory]
    [InlineData(19, 0, false)]
    [InlineData(19, 1, true)]
    public void Sending_after_the_deadline_is_late(int hour, int minute, bool late) =>
        Assert.Equal(late, Day(Homework).Send("homework", At(hour, minute)).Item(Homework).IsLate);

    [Fact]
    public void Editing_chores_updates_the_day_but_keeps_what_was_already_sent()
    {
        var day = Day(Shoes, Music).Send("shoes", At(15), "photo");

        day = day.WithChores([Shoes with { Name = "Renamed" }, Homework]);

        Assert.Equal(["Shoes", "Homework"], day.Items.Select(i => i.Name));
        Assert.Equal(ItemStatus.Waiting, day.Item(Shoes).Status);
    }

    [Fact]
    public void Removing_a_chore_keeps_it_once_sent() =>
        Assert.Single(Day(Shoes, Music).Send("shoes", At(15), "photo").WithChores([]).Items);

    [Fact]
    public void Another_kids_chores_never_appear() =>
        Assert.Empty(Day(Music with { KidId = "other" }).Items);
}
