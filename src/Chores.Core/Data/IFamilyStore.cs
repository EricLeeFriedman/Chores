using Chores.Core.Model;

namespace Chores.Core.Data;

/// <summary>
/// The family's data. Implementations do all their work off the calling thread, so it is always
/// safe to call from the UI.
/// </summary>
public interface IFamilyStore
{
    /// <summary>Raised on any thread when a day changes, on this phone or another.</summary>
    event Action<KidDay>? DayChanged;

    Task<IReadOnlyList<Person>> GetPeopleAsync(CancellationToken cancel = default);

    /// <summary>The kid's days in the range, both ends included, oldest first.</summary>
    Task<IReadOnlyList<KidDay>> GetDaysAsync(string kidId, DateOnly from, DateOnly to, CancellationToken cancel = default);

    /// <summary>Applies a change to the latest version of a day, so two people can't overwrite each other.</summary>
    Task<KidDay> UpdateDayAsync(string kidId, DateOnly date, Func<KidDay, KidDay> change, CancellationToken cancel = default);
}
