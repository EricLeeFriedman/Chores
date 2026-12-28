using Chores.Core.Data;
using Chores.Core.Model;
using Chores.Core.ViewModels;
using static Chores.Core.Tests.TestData;

namespace Chores.Core.Tests;

public class ViewModelTests
{
    private static readonly Person Maya = new("maya", "Maya", Role.Kid);
    private static readonly Person Dad = new("dad", "Dad", Role.Parent);

    private readonly FixedClock _clock = new(At(16));
    private readonly QueuedUi _ui = new();
    private readonly FakePhotoStore _photos = new();
    private readonly FakeFamilyStore _store = new(At(16));

    [Fact]
    public void Kid_sees_what_to_act_on_first()
    {
        var kid = ShowKid();

        Assert.Equal("Maya, Thursday", kid.Greeting);
        Assert.Equal("Not cleared yet", kid.Status);
        Assert.Equal("1 of 4 approved", kid.Progress);
        Assert.Equal("Try again: One shoe is on the floor", kid.Chores[0].Detail);
        Assert.Equal(ItemStatus.Approved, kid.Chores[^1].Status);
    }

    [Fact]
    public async Task Sent_chore_reaches_the_parent_and_the_approval_reaches_the_kid()
    {
        var kid = ShowKid();
        var parent = ShowParent();

        await kid.SendAsync("maya-music");
        _ui.Run();
        var row = Assert.Single(parent.Waiting, w => w.Item.ChoreId == "maya-music");
        Assert.Equal("Maya, 4:00 PM, no photo", row.Detail);

        await parent.Review(row).ApproveAsync();
        _ui.Run();
        Assert.DoesNotContain(parent.Waiting, w => w.Item.ChoreId == "maya-music");
        Assert.Equal("2 of 4 approved", kid.Progress);
    }

    [Fact]
    public async Task Parent_can_still_review_yesterday()
    {
        await ShowKid().SendAsync("maya-music");

        _clock.Now = At(7, 0, dayOffset: 1);
        var parent = ShowParent();

        Assert.Contains(parent.Waiting, w => w.Detail == "Maya, Thu 4:00 PM, no photo");
        Assert.All(parent.Kids, k => Assert.Equal("Nothing to do today", k.Detail));
    }

    [Fact]
    public async Task Photo_reaches_the_parent_with_the_chore()
    {
        await ShowKid().SendAsync("maya-shoes", [1, 2, 3]);

        var parent = ShowParent();
        var row = Assert.Single(parent.Waiting, w => w.Item.ChoreId == "maya-shoes");

        Assert.Equal("Maya, 4:00 PM", row.Detail);
        Assert.Equal([1, 2, 3], await parent.Review(row).FindPhotoAsync());
    }

    [Fact]
    public async Task Parent_can_decide_while_the_list_is_covered()
    {
        var parent = ShowParent();
        var row = Assert.Single(parent.Waiting);
        parent.Hide();

        await parent.Review(row).SendBackAsync("Ten more minutes");
        parent.Show(Dad);
        _ui.Run();

        Assert.Empty(parent.Waiting);
    }

    [Fact]
    public async Task Parent_sees_a_kids_whole_day_with_what_needs_them_first()
    {
        await ShowKid().SendAsync("maya-music");
        var day = ShowDay();

        Assert.Equal("Maya's Thursday", day.Title);
        Assert.Equal("Not cleared", day.Status);
        Assert.Equal(
            [
                ("Practice musical instrument", "Sent 4:00 PM", "Review"),
                ("Put shoes on the shoe rack", "Sent back 4:00 PM by you: One shoe is on the floor", "Mark done"),
                ("Finish homework", "Not started", "Mark done"),
                ("Unpack lunch", "Sent 4:00 PM, approved 4:00 PM by you", null),
            ],
            day.Chores.Select(c => (c.Name, c.Detail, c.Action)));
    }

    [Fact]
    public async Task Parent_can_mark_a_chore_done_and_take_it_back()
    {
        var day = ShowDay();

        await day.ToggleDoneAsync(Homework());
        _ui.Run();
        Assert.Equal(("Marked done 4:00 PM by you", "Undo"), (Homework().Detail, Homework().Action));

        await day.ToggleDoneAsync(Homework());
        _ui.Run();
        Assert.Equal("Not started", Homework().Detail);

        DayRow Homework() => day.Chores.Single(c => c.Name == "Finish homework");
    }

    [Fact]
    public async Task Excusing_a_day_clears_the_kid()
    {
        var kid = ShowKid();
        var day = ShowDay();

        await day.ToggleExcusedAsync();
        _ui.Run();
        Assert.Equal(("Excused", "Undo"), (day.Status, day.ExcuseAction));
        Assert.Equal(("Cleared", "Today is excused"), (kid.Status, kid.Progress));

        await day.ToggleExcusedAsync();
        _ui.Run();
        Assert.Equal("Not cleared yet", kid.Status);
    }

    [Fact]
    public async Task Hidden_screen_stops_listening()
    {
        var kid = ShowKid();
        var parent = ShowParent();
        await kid.SendAsync("maya-music");

        // The change is already queued for the screens when they are hidden.
        kid.Hide();
        parent.Hide();
        _ui.Run();

        Assert.Equal(0, _store.WatchCount);
        Assert.DoesNotContain(kid.Chores, c => c.Status == ItemStatus.Waiting);
        Assert.Single(parent.Waiting);
    }

    private KidTodayViewModel ShowKid()
    {
        var kid = new KidTodayViewModel(_store, _photos, _ui, _clock);
        kid.Show(Maya);
        _ui.Run();
        return kid;
    }

    private ParentDayViewModel ShowDay()
    {
        var parent = ShowParent();
        var day = parent.Open(parent.Kids.Single(k => k.Name == "Maya"));
        day.Show();
        _ui.Run();
        return day;
    }

    private ParentHomeViewModel ShowParent()
    {
        var parent = new ParentHomeViewModel(_store, _photos, _ui, _clock);
        parent.Show(Dad);
        _ui.Run();
        return parent;
    }
}
