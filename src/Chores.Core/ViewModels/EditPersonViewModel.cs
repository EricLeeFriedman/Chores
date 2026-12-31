using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>Someone new in the family, or changes to someone who is in it.</summary>
public sealed partial class EditPersonViewModel : ObservableObject
{
    private readonly IFamilyStore _store;
    private readonly Person? _person;
    private readonly bool _isMe;
    private readonly IReadOnlyCollection<string> _taken;
    private readonly string _newId = Guid.NewGuid().ToString("N");
    private readonly Choice _kid = new("Kid");
    private readonly Choice _parent = new("Parent");

    public EditPersonViewModel(IFamilyStore store, Person? person, bool isMe, IReadOnlyCollection<string> taken)
    {
        _store = store;
        _person = person;
        _isMe = isMe;
        _taken = taken;
        Name = person?.Name ?? "";
        Email = person?.Email ?? "";
        PickRole(person?.Role == Role.Parent ? _parent : _kid);
    }

    public bool IsNew => _person is null;

    public string Title => IsNew ? "Add someone" : _person!.Name;

    /// <summary>Parents can't remove themselves or become a kid, so a family always has a parent.</summary>
    public bool CanChangeAccess => !_isMe;

    /// <summary>A parent who is known by their email address stays one, because kids can't have it.</summary>
    public bool CanChangeRole => CanChangeAccess && _person?.Email is null;

    public bool CanRemove => !IsNew && CanChangeAccess;

    public IReadOnlyList<Choice> Roles => [_kid, _parent];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    public partial string Name { get; set; }

    /// <summary>
    /// Lets a parent sign in with Google too, if there is one. It can't change once they are added.
    /// Kids never have one, so the family keeps no more about them than it needs.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave), nameof(IsTaken))]
    public partial string Email { get; set; }

    public bool ShowsEmail => _parent.IsOn && (IsNew || _person!.Email is not null);

    public bool IsTaken => IsNew && _taken.Contains(Id);

    public bool CanSave => !string.IsNullOrWhiteSpace(Name) && (HasNoEmail || IsEmail(Id)) && !IsTaken;

    public void PickRole(Choice role)
    {
        _kid.IsOn = role == _kid;
        _parent.IsOn = role == _parent;
        OnPropertyChanged(nameof(ShowsEmail));
        OnPropertyChanged(nameof(IsTaken));
        OnPropertyChanged(nameof(CanSave));
    }

    public Task SaveAsync() => _store.SaveAsync(new Person(Id, Name.Trim(), _parent.IsOn ? Role.Parent : Role.Kid));

    public Task<string> CreateJoinCodeAsync() => _store.CreateJoinCodeAsync(Id);

    public Task RemoveAsync() => _store.RemovePersonAsync(Id);

    private bool HasNoEmail => !ShowsEmail || string.IsNullOrWhiteSpace(Email);

    // An existing id is kept as it is, because it is what the person is known by.
    private string Id => _person?.Id ?? (HasNoEmail ? _newId : Email.Trim().ToLowerInvariant());

    private static bool IsEmail(string text) =>
        text.Split('@') is [{ Length: > 0 }, { Length: > 0 } domain] && domain.Contains('.') && !text.Any(c => char.IsWhiteSpace(c) || c == '/');
}
