using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>Someone in the family, as a parent sees them.</summary>
public sealed record FamilyRow(Person Person, string Name, string Detail);

/// <summary>Everyone who can use the app, for a parent to change.</summary>
public sealed partial class FamilyViewModel(IFamilyStore store, IUiThread ui, Person me) : ObservableObject
{
    private IDisposable? _watch;
    private int _showing;

    [ObservableProperty]
    public partial IReadOnlyList<FamilyRow> People { get; private set; } = [];

    public void Show()
    {
        Hide();
        var showing = _showing;
        _watch = store.WatchPeople(people => ui.Post(() =>
        {
            // Skip anything still queued from before the screen was hidden.
            if (showing == _showing)
            {
                People =
                [
                    .. from person in people
                       orderby person.Role descending, person.Name
                       select new FamilyRow(person, person.Id == me.Id ? $"{person.Name} (you)" : person.Name, person.Email is { } email ? $"{person.Role}, {email}" : $"{person.Role}"),
                ];
            }
        }));
    }

    public void Hide()
    {
        _showing++;
        _watch?.Dispose();
    }

    /// <summary>For adding someone, or changing them.</summary>
    public EditPersonViewModel Edit(Person? person = null) =>
        new(store, person, isMe: person?.Id == me.Id, [.. People.Select(p => p.Person.Id)]);
}
