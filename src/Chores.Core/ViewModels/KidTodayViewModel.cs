using System.Globalization;
using Chores.Core.Data;
using Chores.Core.Model;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>The kid's list for today and whether they are cleared.</summary>
public sealed partial class KidTodayViewModel(IFamilyStore store, IPhotoStore photos, IUiThread ui, TimeProvider clock) : ObservableObject
{
    private Person? _kid;
    private KidDay? _day;
    private IDisposable? _watch;
    private int _showing;

    [ObservableProperty]
    public partial string Greeting { get; private set; } = "";

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    [ObservableProperty]
    public partial string Progress { get; private set; } = "";

    [ObservableProperty]
    public partial double ProgressFraction { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<ChoreRow> Chores { get; private set; } = [];

    /// <summary>Call each time the screen appears, so a new day shows a new list.</summary>
    public void Show(Person kid)
    {
        Hide();
        _kid = kid;

        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var showing = _showing;
        _watch = store.WatchDays(kid.Id, today, today, days => ui.Post(() =>
        {
            // Skip anything still queued from before the screen was hidden.
            if (showing == _showing)
            {
                Show(days.FirstOrDefault() ?? new KidDay { KidId = kid.Id, Date = today });
            }
        }));
    }

    public void Hide()
    {
        _showing++;
        _watch?.Dispose();
    }

    /// <summary>Tells the parents a chore is done. With a photo, this needs a connection and throws without one.</summary>
    public async Task SendAsync(string choreId, byte[]? jpeg = null)
    {
        if (_day is { } day)
        {
            var photoId = jpeg is null ? null : await photos.SaveAsync(day.KidId, jpeg);
            await store.SaveAsync(day, day.Send(choreId, clock.GetLocalNow(), photoId));
        }
    }

    public Task<byte[]?> FindExampleAsync(string photoId) => photos.FindExampleAsync(photoId);

    private void Show(KidDay day)
    {
        if (_kid is null)
        {
            return;
        }

        _day = day;
        Greeting = $"{_kid.Name}, {day.Date.ToString("dddd", CultureInfo.InvariantCulture)}";
        Status = day.IsCleared ? "Cleared" : "Not cleared yet";
        Progress = day switch
        {
            { Excused: true } => "Today is excused",
            { Items.Count: 0 } => "Nothing to do today",
            _ => $"{day.ApprovedCount} of {day.Items.Count} approved",
        };
        ProgressFraction = day.IsCleared ? 1 : (double)day.ApprovedCount / day.Items.Count;
        Chores = [.. day.Items.OrderBy(i => Order(i.Status)).Select(ChoreRow.From)];
    }

    // What the kid can act on comes first.
    private static int Order(ItemStatus status) => status switch
    {
        ItemStatus.SentBack => 0,
        ItemStatus.ToDo => 1,
        ItemStatus.Waiting => 2,
        _ => 3,
    };
}
