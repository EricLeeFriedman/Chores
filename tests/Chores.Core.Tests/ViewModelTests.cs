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
    private readonly SamplePhotoStore _photos = new();
    private readonly SampleFamilyStore _store;

    public ViewModelTests() => _store = new SampleFamilyStore(_clock);

    [Fact]
    public async Task Kid_sees_what_to_act_on_first()
    {
        var kid = new KidTodayViewModel(_store, _photos, _ui, _clock);
        await kid.ShowAsync(Maya);

        Assert.Equal("Maya, Thursday", kid.Greeting);
        Assert.Equal("Not cleared yet", kid.Status);
        Assert.Equal("1 of 4 approved", kid.Progress);
        Assert.Equal("Try again: One shoe is on the floor", kid.Chores[0].Detail);
        Assert.Equal(ItemStatus.Approved, kid.Chores[^1].Status);
    }

    [Fact]
    public async Task Sent_chore_reaches_the_parent_and_the_approval_reaches_the_kid()
    {
        var kid = new KidTodayViewModel(_store, _photos, _ui, _clock);
        var parent = new ParentHomeViewModel(_store, _photos, _ui, _clock);
        await kid.ShowAsync(Maya);
        await parent.ShowAsync(Dad);

        await kid.SendAsync("maya-music");
        _ui.Run();
        var row = Assert.Single(parent.Waiting, w => w.ChoreId == "maya-music");
        Assert.Equal("Maya, 4:00 PM, no photo", row.Detail);

        await parent.ApproveCommand.ExecuteAsync(row);
        Assert.DoesNotContain(parent.Waiting, w => w.ChoreId == "maya-music");

        _ui.Run();
        Assert.Equal("2 of 4 approved", kid.Progress);
    }

    [Fact]
    public async Task Parent_can_still_review_yesterday()
    {
        var kid = new KidTodayViewModel(_store, _photos, _ui, _clock);
        await kid.ShowAsync(Maya);
        await kid.SendAsync("maya-music");

        _clock.Now = At(7, 0, dayOffset: 1);
        var parent = new ParentHomeViewModel(_store, _photos, _ui, _clock);
        await parent.ShowAsync(Dad);

        Assert.Contains(parent.Waiting, w => w.Detail == "Maya, Thu 4:00 PM, no photo");
    }

    [Fact]
    public async Task Photo_reaches_the_parent_with_the_chore()
    {
        var kid = new KidTodayViewModel(_store, _photos, _ui, _clock);
        await kid.ShowAsync(Maya);
        await kid.SendAsync("maya-shoes", [1, 2, 3]);

        var parent = new ParentHomeViewModel(_store, _photos, _ui, _clock);
        await parent.ShowAsync(Dad);
        var row = Assert.Single(parent.Waiting, w => w.ChoreId == "maya-shoes");

        Assert.Equal("Maya, 4:00 PM", row.Detail);
        Assert.Equal([1, 2, 3], await parent.FindPhotoAsync(row));
    }

    [Fact]
    public async Task Hidden_screen_stops_listening()
    {
        var kid = new KidTodayViewModel(_store, _photos, _ui, _clock);
        await kid.ShowAsync(Maya);
        kid.Hide();

        await _store.UpdateDayAsync("maya", Today, d => d.Send("maya-music", At(16)), TestContext.Current.CancellationToken);
        _ui.Run();

        Assert.Equal("1 of 4 approved", kid.Progress);
    }
}
