using Chores.Core.Model;
using Chores.Core.ViewModels;
using static Chores.Core.Tests.TestData;

namespace Chores.Core.Tests;

public class EditingTests
{
    private readonly QueuedUi _ui = new();
    private readonly FakeFamilyStore _store = new(new FixedClock(At(16)));
    private readonly FakePhotoStore _photos = new();
    private readonly ParentChoresViewModel _parent;

    public EditingTests()
    {
        _parent = new ParentChoresViewModel(_store, _photos, _ui, new FixedClock(At(16)));
        _parent.Show();
        _ui.Run();
        Pick("Maya");
    }

    [Fact]
    public void Shows_one_kids_chores_at_a_time()
    {
        Assert.Equal(["Finish homework", "Practice musical instrument", "Put shoes on the shoe rack", "Unpack lunch"], _parent.Chores.Select(c => c.Name));
        Assert.Equal("Every day, photo", Row("Put shoes on the shoe rack").Detail);

        Pick("Josie");
        Assert.Single(_parent.Chores);
        Assert.Equal(["Josie, selected", "Maya"], _parent.KidChoices.Select(k => k.Spoken));
    }

    [Fact]
    public async Task A_new_chore_starts_with_a_photo_on_school_days()
    {
        var edit = _parent.Edit();
        Assert.False(edit.CanSave);

        edit.Name = " Feed the cat ";
        Assert.True(edit.CanSave);
        await edit.SaveAsync();
        _ui.Run();

        Assert.Equal("Mon to Fri, photo", Row("Feed the cat").Detail);
    }

    [Fact]
    public async Task A_chore_needs_a_day_unless_it_is_one_time()
    {
        var edit = _parent.Edit();
        edit.Name = "Feed the cat";
        foreach (var day in edit.DayChoices.Where(d => d.IsOn).ToList())
        {
            edit.PickDay(day);
        }

        Assert.False(edit.CanSave);
        edit.PickMode(edit.OneTime);
        Assert.True(edit.CanSave);
        await edit.SaveAsync();
        _ui.Run();

        Assert.Equal("Thu Jan 14 only, photo", Row("Feed the cat").Detail);
    }

    [Fact]
    public async Task Changing_a_chore_keeps_everything_else()
    {
        var before = Row("Put shoes on the shoe rack").Chore;
        var edit = _parent.Edit(before);
        edit.PickDay(edit.DayChoices[6]);
        edit.HasDeadline = true;
        await edit.SaveAsync();
        _ui.Run();

        var row = Row("Put shoes on the shoe rack");
        Assert.Equal("Mon, Tue, Wed, Thu, Fri, Sat, photo, by 7:00 PM", row.Detail);
        Assert.Equivalent(before with { Days = Weekdays.EveryDay & ~Weekdays.Sunday, Deadline = new(19, 0) }, row.Chore, strict: true);
    }

    [Fact]
    public async Task Chores_can_be_paused_copied_and_removed()
    {
        var chore = Row("Unpack lunch").Chore;
        await _parent.CopyAsync(chore, Assert.Single(_parent.OtherKids));
        await _parent.SetPausedAsync(chore, true);
        _ui.Run();
        Assert.Equal("Paused, Every day", Row("Unpack lunch").Detail);

        await _parent.RemoveAsync(chore);
        _ui.Run();
        Assert.DoesNotContain(_parent.Chores, c => c.Name == "Unpack lunch");

        Pick("Josie");
        Assert.Equal("Every day", Row("Unpack lunch").Detail);
    }

    [Fact]
    public async Task One_time_chores_leave_the_list_once_their_day_is_over()
    {
        await _store.SaveAsync(new Chore { Id = "old", KidId = "maya", Name = "Rake leaves", OnlyOn = Today.AddDays(-1) });
        _ui.Run();

        Assert.DoesNotContain(_parent.Chores, c => c.Name == "Rake leaves");
    }

    [Fact]
    public async Task Example_photos_are_kept_and_can_be_removed()
    {
        var edit = _parent.Edit(Row("Unpack lunch").Chore);
        edit.AddExample([1]);
        edit.AddExample([2]);
        edit.AddExample([3]);
        Assert.False(edit.CanAddExample);
        await edit.SaveAsync();
        _ui.Run();

        edit = _parent.Edit(Row("Unpack lunch").Chore);
        Assert.Equal([2], await edit.FindAsync(edit.Examples[1]));
        edit.RemoveExample(edit.Examples[0]);
        Assert.Equal(1, edit.ExamplesLeft);
        await edit.SaveAsync();
        _ui.Run();

        Assert.Equal(2, Row("Unpack lunch").Chore.Examples.Count);
    }

    [Fact]
    public async Task Saving_can_be_tried_again_after_a_lost_connection()
    {
        var edit = _parent.Edit(Row("Unpack lunch").Chore);
        edit.AddExample([1]);
        _photos.FailOnce = true;
        await Assert.ThrowsAsync<IOException>(edit.SaveAsync);
        Assert.Empty(Row("Unpack lunch").Chore.Examples);

        await edit.SaveAsync();
        _ui.Run();
        Assert.Equal([1], await _photos.FindExampleAsync(Assert.Single(Row("Unpack lunch").Chore.Examples)));
    }

    private SetUpRow Row(string name) => Assert.Single(_parent.Chores, c => c.Name == name);

    private void Pick(string kid) => _parent.Pick(_parent.KidChoices.Single(k => k.Text == kid));
}
