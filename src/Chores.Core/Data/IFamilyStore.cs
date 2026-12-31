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

    /// <summary>Lets someone into the family, or changes who they are. Only parents may.</summary>
    Task SaveAsync(Person person);

    /// <summary>
    /// Makes a code that lets one phone join as this person, once and within a day. Only parents
    /// may. It has to reach the server before it works, so it throws without a connection.
    /// </summary>
    Task<string> CreateJoinCodeAsync(string personId);

    /// <summary>Takes away someone's access. Their chores come back if they are added again.</summary>
    Task RemovePersonAsync(string personId);

    /// <summary>
    /// Watches the days in the range, both ends included. Days with nothing to do are left out.
    /// Kids may only watch their own days, so they must pass their id. Null watches every kid.
    /// </summary>
    IDisposable WatchDays(string? kidId, DateOnly from, DateOnly to, Action<IReadOnlyList<KidDay>> changed);

    /// <summary>
    /// The score over every day before today. It is counted on the server, because the phone doesn't
    /// keep years of days, so it needs a connection and throws without one.
    /// </summary>
    Task<Score> ScoreAllTimeAsync(string kidId, DateOnly today);

    /// <summary>Watches what parents have set up for every kid. Only parents may.</summary>
    IDisposable WatchChores(Action<IReadOnlyList<Chore>> changed);

    /// <summary>Watches what a high score unlocks, in a parent's own words, by kid id. Only parents may.</summary>
    IDisposable WatchPrivileges(Action<IReadOnlyDictionary<string, string>> changed);

    Task SavePrivilegesAsync(string kidId, string privileges);

    /// <summary>
    /// Saves what differs between the two. It doesn't wait for a connection: watches show the
    /// change at once, and show it undone if someone else had already decided.
    /// </summary>
    Task SaveAsync(KidDay before, KidDay after);

    /// <summary>
    /// Adds a chore, or changes the one with its id. Today's list follows, unless the kid has
    /// already sent it. Past days never change. Like the other changes, it doesn't wait for a connection.
    /// </summary>
    Task SaveAsync(Chore chore);

    /// <summary>Removes a chore from today's list, unless the kid has already sent it, and from days to come.</summary>
    Task RemoveChoreAsync(string choreId);
}
