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
    private readonly FakeFamilyStore _store = new(new FixedClock(At(16)));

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
    public void Scores_show_the_week_the_month_and_all_time()
    {
        // Today is a Thursday, so two days ago is this week and five days ago is last week.
        AddPast(daysAgo: 2, done: 9, missed: 1);
        AddPast(daysAgo: 5, done: 8, missed: 0);
        AddPast(daysAgo: 31, done: 0, missed: 2);
        var history = ShowHistory(Maya);

        Assert.Equal(("90%", "9 of 10, through yesterday"), (history.Week, history.WeekDetail));
        Assert.Equal(("94%", "On or above the 90% line"), (history.Month, history.MonthDetail));
        Assert.Equal("85%", history.AllTime);
        Assert.Equal(
            [("Tuesday", "9 of 10 approved", ItemStatus.SentBack), ("Today", "1 of 4 approved", ItemStatus.ToDo)],
            history.Days.Select(d => (d.Name, d.Detail, d.Status)));

        history.PickWeek(history.Weeks[1]);
        Assert.Equal(("100%", "8 of 8"), (history.Week, history.WeekDetail));
        Assert.Equal(("Saturday", ItemStatus.Approved), (history.Days.Single().Name, history.Days.Single().Status));
    }

    [Fact]
    public void Parent_switches_between_kids_even_without_a_connection()
    {
        AddPast(daysAgo: 1, done: 1, missed: 1);
        _store.IsOffline = true;
        var history = ShowHistory(Dad);
        Assert.Equal(("", "Nothing has counted yet"), (history.Week, history.WeekDetail));

        history.PickKid(history.KidChoices.Single(k => k.Text == "Maya"));
        _ui.Run();
        Assert.Equal(("50%", "40 below the 90% line", "–"), (history.Week, history.MonthDetail, history.AllTime));
        Assert.Equal("Maya's Wednesday", history.Open(history.Days[0]).Title);
    }

    [Fact]
    public async Task Privileges_unlock_at_ninety_percent()
    {
        AddPast(daysAgo: 1, done: 9, missed: 1);
        var history = ShowHistory(Dad);
        Assert.Equal("Locked until 90%", history.PrivilegesTitle);

        history.PickKid(history.KidChoices.Single(k => k.Text == "Maya"));
        await history.SavePrivilegesAsync("Later bedtime");
        _ui.Run();
        Assert.Equal(("Unlocked", "Later bedtime"), (history.PrivilegesTitle, history.PrivilegesDetail));

        history.PickKid(history.KidChoices.Single(k => k.Text == "Josie"));
        _ui.Run();
        Assert.Equal("", history.Privileges);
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

    private void AddPast(int daysAgo, int done, int missed) => _store.Put(new KidDay
    {
        KidId = "maya",
        Date = Today.AddDays(-daysAgo),
        Items =
        [
            .. Enumerable.Range(0, done + missed).Select(i => new DayItem
            {
                ChoreId = $"{i}",
                Name = $"{i}",
                Status = i < done ? ItemStatus.Approved : ItemStatus.ToDo,
            }),
        ],
    });

    [Fact]
    public async Task Parent_adds_changes_and_removes_someone()
    {
        var parent = ShowParent();
        var family = ShowFamily(parent);
        Assert.Equal(["Dad (you)", "Josie", "Maya"], family.People.Select(p => p.Name));

        var add = family.Edit();
        Assert.False(add.CanSave);
        Assert.False(add.ShowsEmail);
        add.Name = "Robin";
        Assert.True(add.CanSave);
        add.PickRole(add.Roles[1]);
        Assert.True(add.ShowsEmail);
        add.Email = "robin";
        Assert.False(add.CanSave);
        add.Email = " Robin@Example.com ";
        Assert.True(add.CanSave);
        await add.SaveAsync();
        _ui.Run();
        var robin = family.People.Single(p => p.Name == "Robin").Person;
        Assert.Equal(new Person("robin@example.com", "Robin", Role.Parent), robin);
        Assert.Contains(family.People, p => p.Detail == "Parent, robin@example.com");

        var again = family.Edit();
        again.Name = "Robin";
        again.PickRole(again.Roles[1]);
        again.Email = "robin@example.com";
        Assert.True(again.IsTaken);
        Assert.False(again.CanSave);

        var edit = family.Edit(robin);
        Assert.False(edit.CanChangeRole);
        edit.Name = "Rob";
        await edit.SaveAsync();
        _ui.Run();
        Assert.Contains(family.People, p => p.Name == "Rob");

        await family.Edit(robin).RemoveAsync();
        _ui.Run();
        Assert.DoesNotContain(family.People, p => p.Name == "Rob");
    }

    [Fact]
    public async Task Kid_never_gets_an_address()
    {
        var parent = ShowParent();
        var family = ShowFamily(parent);
        var add = family.Edit();
        add.Name = "Robin";
        add.PickRole(add.Roles[1]);
        add.Email = "robin@example.com";
        add.PickRole(add.Roles[0]);
        Assert.False(add.ShowsEmail);
        await add.SaveAsync();
        _ui.Run();

        var robin = family.People.Single(p => p.Name == "Robin").Person;
        Assert.Null(robin.Email);
        Assert.Contains(parent.Kids, k => k.Name == "Robin");
        Assert.True(family.Edit(robin).CanChangeRole);
    }

    [Fact]
    public async Task Parent_adds_someone_without_an_address_and_gets_a_code()
    {
        var family = ShowFamily(ShowParent());
        var add = family.Edit();
        add.Name = "Robin";
        Assert.True(add.CanSave);
        await add.SaveAsync();
        _ui.Run();

        var row = family.People.Single(p => p.Name == "Robin");
        Assert.Equal("Kid", row.Detail);
        var edit = family.Edit(row.Person);
        Assert.False(edit.ShowsEmail);
        Assert.Equal($"code for {row.Person.Id}", await add.CreateJoinCodeAsync());
        Assert.Equal($"code for {row.Person.Id}", await edit.CreateJoinCodeAsync());
    }

    [Fact]
    public void Parent_cannot_lock_themselves_out()
    {
        var family = ShowFamily(ShowParent());

        var me = family.Edit(Dad);
        Assert.False(me.CanChangeAccess);
        Assert.False(me.CanRemove);
        Assert.True(family.Edit(Maya).CanRemove);
        Assert.False(family.Edit().CanRemove);
    }

    [Fact]
    public async Task Parent_without_kids_is_told_to_add_them()
    {
        var parent = ShowParent();
        Assert.False(parent.HasNoKids);

        await _store.RemovePersonAsync("maya");
        await _store.RemovePersonAsync("josie");
        _ui.Run();
        Assert.True(parent.HasNoKids);
        Assert.Empty(parent.Kids);
    }

    private FamilyViewModel ShowFamily(ParentHomeViewModel parent)
    {
        var family = parent.OpenFamily();
        family.Show();
        _ui.Run();
        return family;
    }

    private HistoryViewModel ShowHistory(Person viewer)
    {
        var history = new HistoryViewModel(_store, _photos, _ui, _clock, viewer);
        history.Show();
        _ui.Run();
        return history;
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
