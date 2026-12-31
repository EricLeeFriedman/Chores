using System.Globalization;
using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>A chore as a parent sees it in the list of what is set up.</summary>
public sealed record SetUpRow(Chore Chore, string Name, string Detail);

/// <summary>What each kid has to do, for a parent to change.</summary>
public sealed partial class ParentChoresViewModel(IFamilyStore store, IPhotoStore photos, IUiThread ui, TimeProvider clock) : ObservableObject
{
    private IReadOnlyList<Person> _kids = [];
    private IReadOnlyList<Chore> _chores = [];
    private IDisposable? _peopleWatch;
    private IDisposable? _choresWatch;
    private int _showing;

    [ObservableProperty]
    public partial IReadOnlyList<Choice> KidChoices { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasKid))]
    public partial Person? Kid { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<SetUpRow> Chores { get; private set; } = [];

    /// <summary>True once it is known that nobody has been added to do chores yet.</summary>
    [ObservableProperty]
    public partial bool HasNoKids { get; private set; }

    public bool HasKid => Kid is not null;

    /// <summary>The kids other than the one shown, for copying a chore to.</summary>
    public IEnumerable<Person> OtherKids => _kids.Where(k => k != Kid);

    public void Show()
    {
        Hide();
        var showing = _showing;
        _peopleWatch = store.WatchPeople(people => Update(() =>
        {
            _kids = [.. people.Where(p => p.Role == Role.Kid).OrderBy(p => p.Name)];
            HasNoKids = _kids.Count == 0;
            KidChoices = [.. _kids.Select(k => new Choice(k.Name))];
            Select(_kids.FirstOrDefault(k => k.Id == Kid?.Id) ?? _kids.FirstOrDefault());
        }));
        _choresWatch = store.WatchChores(chores => Update(() =>
        {
            _chores = chores;
            Refresh();
        }));

        void Update(Action update) => ui.Post(() =>
        {
            // Skip anything still queued from before the screen was hidden.
            if (showing == _showing)
            {
                update();
            }
        });
    }

    public void Hide()
    {
        _showing++;
        _peopleWatch?.Dispose();
        _choresWatch?.Dispose();
    }

    public void Pick(Choice kid) => Select(_kids[KidChoices.ToList().IndexOf(kid)]);

    /// <summary>For adding a chore, or changing one.</summary>
    public EditChoreViewModel Edit(Chore? chore = null) => new(store, photos, Kid!, chore, Today);

    public Task SetPausedAsync(Chore chore, bool paused) => store.SaveAsync(chore with { Paused = paused });

    public Task RemoveAsync(Chore chore) => store.RemoveChoreAsync(chore.Id);

    public Task CopyAsync(Chore chore, Person kid) =>
        store.SaveAsync(chore with { Id = EditChoreViewModel.NewId(), KidId = kid.Id });

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private void Select(Person? kid)
    {
        Kid = kid;
        foreach (var (choice, person) in KidChoices.Zip(_kids))
        {
            choice.IsOn = person == kid;
        }

        Refresh();
    }

    private void Refresh()
    {
        var today = Today;
        Chores =
        [
            .. from chore in _chores
               where chore.KidId == Kid?.Id && !(chore.OnlyOn < today)
               orderby chore.Name
               select new SetUpRow(chore, chore.Name, Describe(chore)),
        ];
    }

    private static string Describe(Chore chore)
    {
        return string.Join(", ", Parts());

        IEnumerable<string> Parts()
        {
            if (chore.Paused)
            {
                yield return "Paused";
            }

            yield return chore.OnlyOn is { } date
                ? $"{date.ToString("ddd MMM d", CultureInfo.InvariantCulture)} only"
                : Describe(chore.Days);

            if (chore.NeedsPhoto)
            {
                yield return "photo";
            }

            if (chore.Deadline is { } deadline)
            {
                yield return $"by {ChoreRow.Clock(deadline)}";
            }
        }
    }

    private static string Describe(Weekdays days) => days switch
    {
        Weekdays.EveryDay => "Every day",
        Weekdays.SchoolDays => "Mon to Fri",
        Weekdays.Saturday | Weekdays.Sunday => "Weekends",
        _ => string.Join(", ", EditChoreViewModel.Week.Where(d => days.HasFlag(d)).Select(d => d.ToString()[..3])),
    };
}
