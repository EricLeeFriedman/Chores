using Chores.Core.Model;

namespace Chores.Core.Data;

/// <summary>
/// The family's data. Implementations do all their work off the calling thread, so it is always
/// safe to call from the UI.
/// </summary>
/// <remarks>
/// A watch reports what is known right away and again after every change, on this phone or another.
/// It reports on any thread. Dispose it to stop.
/// </remarks>
public interface IFamilyStore
{
    IDisposable WatchPeople(Action<IReadOnlyList<Person>> changed);

    /// <summary>
    /// Watches the days in the range, both ends included. Days with nothing to do are left out.
    /// Kids may only watch their own days, so they must pass their id. Null watches every kid.
    /// </summary>
    IDisposable WatchDays(string? kidId, DateOnly from, DateOnly to, Action<IReadOnlyList<KidDay>> changed);

    /// <summary>
    /// Saves what differs between the two. It doesn't wait for a connection: watches show the
    /// change at once, and show it undone if someone else had already decided.
    /// </summary>
    Task SaveAsync(KidDay before, KidDay after);
}
