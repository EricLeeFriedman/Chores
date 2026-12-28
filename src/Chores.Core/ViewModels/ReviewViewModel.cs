using Chores.Core.Data;
using Chores.Core.Model;

namespace Chores.Core.ViewModels;

/// <summary>Something a kid sent, for a parent to look at and, if it is still waiting, decide on.</summary>
public sealed class ReviewViewModel(
    IFamilyStore store, IPhotoStore photos, TimeProvider clock, Person parent, KidDay day, DayItem item, string detail)
{
    public string ChoreName => item.Name;

    public string Detail => detail;

    public bool IsWaiting => item.Status == ItemStatus.Waiting;

    public bool HasPhoto => item.PhotoId is not null;

    public IReadOnlyList<string> Examples => item.Examples;

    /// <summary>The photo, or null once it has been deleted.</summary>
    public Task<byte[]?> FindPhotoAsync() => photos.FindAsync(day.KidId, item.PhotoId!);

    public Task<byte[]?> FindExampleAsync(string photoId) => photos.FindExampleAsync(photoId);

    public Task ApproveAsync() => store.SaveAsync(day, day.Approve(item.ChoreId, parent.Id, clock.GetLocalNow()));

    public Task SendBackAsync(string note) =>
        store.SaveAsync(day, day.SendBack(item.ChoreId, parent.Id, note, clock.GetLocalNow()));
}
