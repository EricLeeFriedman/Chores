using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>An example photo, which has an id once it is stored and a JPEG once it is on the phone.</summary>
public sealed class ExamplePhoto
{
    internal string? Id { get; set; }

    internal byte[]? Jpeg { get; set; }
}

/// <summary>A new chore for one kid, or changes to one they have.</summary>
public sealed partial class EditChoreViewModel : ObservableObject
{
    internal static readonly Weekdays[] Week =
    [
        Weekdays.Monday, Weekdays.Tuesday, Weekdays.Wednesday, Weekdays.Thursday,
        Weekdays.Friday, Weekdays.Saturday, Weekdays.Sunday,
    ];

    private const int MaxExamples = 3;

    private static readonly TimeSpan UsualDeadline = new(19, 0, 0);

    private readonly List<ExamplePhoto> _examples;
    private readonly IFamilyStore _store;
    private readonly IPhotoStore _photos;
    private readonly Person _kid;
    private readonly DateOnly _today;

    public EditChoreViewModel(IFamilyStore store, IPhotoStore photos, Person kid, Chore? chore, DateOnly today)
    {
        _store = store;
        _photos = photos;
        _kid = kid;
        _today = today;
        Chore = chore;

        var days = chore is null or { OnlyOn: not null } ? Weekdays.SchoolDays : chore.Days;
        DayChoices = [.. Week.Select(d => new Choice(d.ToString()[..2], d.ToString()) { IsOn = days.HasFlag(d) })];

        Name = chore?.Name ?? "";
        IsOneTime = chore?.OnlyOn is not null;
        Date = (chore?.OnlyOn ?? today).ToDateTime(TimeOnly.MinValue);
        NeedsPhoto = chore?.NeedsPhoto ?? true;
        HasDeadline = chore?.Deadline is not null;
        Deadline = chore?.Deadline?.ToTimeSpan() ?? UsualDeadline;
        _examples = [.. (chore?.Examples ?? []).Select(id => new ExamplePhoto { Id = id })];
    }

    /// <summary>The chore being changed, or null for a new one.</summary>
    public Chore? Chore { get; }

    public bool IsNew => Chore is null;

    public string Title => IsNew ? $"New chore for {_kid.Name}" : $"Edit {_kid.Name}'s chore";

    public string PauseText => Chore is { Paused: true } ? "Resume" : "Pause";

    public Choice Repeats { get; } = new("Repeats");

    public Choice OneTime { get; } = new("One time");

    public IReadOnlyList<Choice> Modes => [Repeats, OneTime];

    public IReadOnlyList<Choice> DayChoices { get; }

    public DateTime FirstDate => _today.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    public partial string Name { get; set; }

    public bool IsOneTime
    {
        get => OneTime.IsOn;
        private set
        {
            OneTime.IsOn = value;
            Repeats.IsOn = !value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanSave));
        }
    }

    [ObservableProperty]
    public partial DateTime Date { get; set; }

    [ObservableProperty]
    public partial bool NeedsPhoto { get; set; }

    [ObservableProperty]
    public partial bool HasDeadline { get; set; }

    [ObservableProperty]
    public partial TimeSpan Deadline { get; set; }

    public IReadOnlyList<ExamplePhoto> Examples => _examples;

    /// <summary>How many more example photos fit.</summary>
    public int ExamplesLeft => MaxExamples - _examples.Count;

    public bool CanAddExample => ExamplesLeft > 0;

    public bool CanSave => !string.IsNullOrWhiteSpace(Name) && (IsOneTime || DayChoices.Any(d => d.IsOn));

    public void PickMode(Choice mode) => IsOneTime = mode == OneTime;

    public void PickDay(Choice day)
    {
        day.IsOn = !day.IsOn;
        OnPropertyChanged(nameof(CanSave));
    }

    public ExamplePhoto AddExample(byte[] jpeg)
    {
        var photo = new ExamplePhoto { Jpeg = jpeg };
        _examples.Add(photo);
        OnPropertyChanged(nameof(CanAddExample));
        return photo;
    }

    public void RemoveExample(ExamplePhoto photo)
    {
        _examples.Remove(photo);
        OnPropertyChanged(nameof(CanAddExample));
    }

    public async Task<byte[]?> FindAsync(ExamplePhoto photo) => photo.Jpeg ??= await _photos.FindExampleAsync(photo.Id!);

    /// <summary>With new example photos, this needs a connection and throws without one. It can then be tried again.</summary>
    public async Task SaveAsync()
    {
        // A removed photo stays stored, because past days and copies of the chore can still show it.
        foreach (var photo in _examples)
        {
            photo.Id ??= await _photos.SaveExampleAsync(photo.Jpeg!);
        }

        await _store.SaveAsync(ToChore());
    }

    private Chore ToChore() => new()
    {
        Id = Chore?.Id ?? NewId(),
        KidId = _kid.Id,
        Name = Name.Trim(),
        Days = IsOneTime ? Weekdays.None : Week.Zip(DayChoices).Where(d => d.Second.IsOn).Aggregate(Weekdays.None, (days, d) => days | d.First),
        OnlyOn = IsOneTime ? DateOnly.FromDateTime(Date) : null,
        NeedsPhoto = NeedsPhoto,
        Deadline = HasDeadline ? TimeOnly.FromTimeSpan(Deadline) : null,
        Paused = Chore?.Paused ?? false,
        Examples = [.. _examples.Select(p => p.Id!)],
    };

    internal static string NewId() => Guid.NewGuid().ToString("N");
}
