using Android.Gms.Extensions;
using Android.Runtime;
using Chores.Core.Data;
using Chores.Core.Model;
using Firebase.Firestore;
using Java.Util.Concurrent;
using GoogleTask = Android.Gms.Tasks.Task;
using Log = Android.Util.Log;

namespace Chores.App.Data;

/// <summary>
/// The family's data in Firestore, which keeps a copy on the phone. That makes screens open right
/// away, and lets changes made without a connection go out later.
/// </summary>
public sealed class FirebaseFamilyStore(TimeProvider clock) : IFamilyStore
{
    private const string LogTag = "Chores";

    private readonly IExecutor _background = Executors.NewSingleThreadExecutor()!;

    public IDisposable WatchPeople(Action<IReadOnlyList<Person>> changed) =>
        new Watch(
            () => Cloud.Firestore.Collection("people"),
            _background,
            people => changed([.. people.Select(p => p.ToPerson())]));

    public IDisposable WatchDays(string? kidId, DateOnly from, DateOnly to, Action<IReadOnlyList<KidDay>> changed) =>
        new Watch(
            () =>
            {
                var items = Cloud.Firestore.Collection("items")
                    .WhereGreaterThanOrEqualTo("date", Documents.ToText(from)!)
                    .WhereLessThanOrEqualTo("date", Documents.ToText(to)!);
                return kidId is null ? items : items.WhereEqualTo("kidId", kidId);
            },
            _background,
            items => changed(Documents.ToDays(items, clock.LocalTimeZone)));

    public IDisposable WatchChores(Action<IReadOnlyList<Chore>> changed) =>
        new Watch(
            () => Cloud.Firestore.Collection("chores"),
            _background,
            chores => changed([.. chores.Select(c => c.ToChore())]));

    public Task SaveAsync(Chore chore) => Task.Run(() =>
        LogFailure(Cloud.Firestore.Collection("chores").Document(chore.Id)
            .Set(new JavaDictionary<string, Java.Lang.Object>(Documents.ToFields(chore)))));

    public Task RemoveChoreAsync(string choreId) => Task.Run(() =>
        LogFailure(Cloud.Firestore.Collection("chores").Document(choreId).Delete()));

    public Task SaveAsync(KidDay before, KidDay after) => Task.Run(() =>
    {
        var items = Cloud.Firestore.Collection("items");
        var old = before.Items.ToDictionary(i => i.ChoreId);

        foreach (var item in after.Items)
        {
            var document = items.Document(Documents.ItemId(after.Date, item.ChoreId));
            if (item != old[item.ChoreId])
            {
                LogFailure(document.Update(Documents.ToChange(item)));
            }

            if (after.Excused != before.Excused)
            {
                LogFailure(document.Update("excused", after.Excused));
            }
        }
    });

    // The write is already queued on the phone. The server can still refuse it, such as when the
    // other parent decided first, and then the watches show the real state again.
    private static async void LogFailure(GoogleTask write)
    {
        try
        {
            await write.AsAsync();
        }
        catch (Exception e)
        {
            Log.Warn(LogTag, $"A change was refused: {e.Message}");
        }
    }

    private sealed class Watch(Func<Query> query, IExecutor executor, Action<IEnumerable<DocumentSnapshot>> changed) : IDisposable
    {
        private readonly Task<IListenerRegistration> _started =
            Task.Run(() => query().AddSnapshotListener(executor, MetadataChanges.Include!, new Listener(changed)));

        public void Dispose() => _started.ContinueWith(
            started => started.Result.Remove(),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
    }

    private sealed class Listener(Action<IEnumerable<DocumentSnapshot>> changed) : Java.Lang.Object, IEventListener
    {
        public void OnEvent(Java.Lang.Object? obj, FirebaseFirestoreException? error)
        {
            if (error is not null)
            {
                Log.Warn(LogTag, $"A watch stopped: {error.Message}");
                return;
            }

            // An empty copy on the phone may only mean that nothing has been fetched yet.
            var documents = (QuerySnapshot)obj!;
            if (!documents.IsEmpty || !documents.Metadata.IsFromCache)
            {
                changed(documents.Documents);
            }
        }
    }
}
