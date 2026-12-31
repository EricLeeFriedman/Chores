using Chores.Core.Data;
using Chores.Core.Model;
using static Chores.Core.Tests.TestData;

namespace Chores.Core.Tests;

public class SampleFamilyTests
{
    private readonly FixedClock _clock = new(At(16));
    private readonly QueuedUi _ui = new();

    [Fact]
    public async Task Chore_sent_as_the_kid_can_be_approved_as_the_parent()
    {
        var sample = new SampleFamily(_clock);
        var kid = new ViewModels.KidTodayViewModel(sample.Store, sample.Photos, _ui, _clock);
        var parent = new ViewModels.ParentHomeViewModel(sample.Store, sample.Photos, _ui, _clock);
        kid.Show(SampleFamily.Kid);
        parent.Show(SampleFamily.Parent);
        _ui.Run();
        Assert.Equal("0 of 3 approved", kid.Progress);

        await kid.SendAsync("alex-homework");
        _ui.Run();
        await parent.Review(parent.Waiting.Single(w => w.Item.ChoreId == "alex-homework")).ApproveAsync();
        _ui.Run();
        Assert.Equal("1 of 3 approved", kid.Progress);
    }

    [Fact]
    public async Task Family_has_a_past_and_a_new_chore_shows_up_today()
    {
        var store = new SampleFamily(_clock).Store;
        Assert.Equal(41, (await store.ScoreAllTimeAsync("alex", Today)).Done);

        await store.SaveAsync(new Chore { Id = "new", KidId = "alex", Name = "New", Days = Weekdays.EveryDay });
        IReadOnlyList<KidDay> days = [];
        using (store.WatchDays("alex", Today, Today, found => days = found))
        {
            Assert.Contains(Assert.Single(days).Items, i => i.ChoreId == "new");
        }
    }
}
