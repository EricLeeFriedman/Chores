namespace Chores.Core.Model;

/// <summary>
/// Everything one kid had to do on one day, and what came of it. This is the permanent record
/// that history and scores are built from.
/// </summary>
/// <remarks>
/// Actions that no longer apply return the day unchanged. If both parents decide on the same
/// chore, the first one settles it and the second changes nothing.
/// All times are in the family's local time.
/// </remarks>
public sealed record KidDay
{
    public required string KidId { get; init; }
    public required DateOnly Date { get; init; }
    public IReadOnlyList<DayItem> Items { get; init; } = [];

    /// <summary>A sick day, holiday or trip. It doesn't count for or against the kid.</summary>
    public bool Excused { get; init; }

    public int ApprovedCount => Items.Count(i => i.Status == ItemStatus.Approved);

    public bool IsCleared => Excused || Items.All(i => i.Status == ItemStatus.Approved);

    public static KidDay Create(string kidId, DateOnly date, IEnumerable<Chore> chores) =>
        new KidDay { KidId = kidId, Date = date }.WithChores(chores);

    /// <summary>Applies the current chore settings, leaving alone anything already sent or decided.</summary>
    public KidDay WithChores(IEnumerable<Chore> chores)
    {
        var started = Items.Where(i => !i.IsUntouched).ToDictionary(i => i.ChoreId);
        var due = chores.Where(c => c.KidId == KidId && c.IsDueOn(Date)).ToList();
        var dueIds = due.Select(c => c.Id).ToHashSet();

        return this with
        {
            Items =
            [
                .. due.Select(c => started.GetValueOrDefault(c.Id) ?? DayItem.From(c)),
                .. started.Values.Where(i => !dueIds.Contains(i.ChoreId)),
            ],
        };
    }

    /// <summary>The kid says it's done. Only possible until midnight on the day itself.</summary>
    public KidDay Send(string choreId, DateTimeOffset now, string? photoId = null) =>
        Change(choreId, item =>
        {
            var canSend = item.Status is ItemStatus.ToDo or ItemStatus.SentBack
                && DateOnly.FromDateTime(now.DateTime) == Date
                && (!item.NeedsPhoto || photoId is not null);

            return canSend
                ? item with
                {
                    Status = ItemStatus.Waiting,
                    SentAt = now,
                    PhotoId = photoId,
                    DecidedAt = null,
                    DecidedBy = null,
                    Note = null,
                }
                : item;
        });

    public KidDay Approve(string choreId, string parentId, DateTimeOffset now) =>
        Change(choreId, item => item.Status == ItemStatus.Waiting
            ? item with { Status = ItemStatus.Approved, DecidedAt = now, DecidedBy = parentId }
            : item);

    public KidDay SendBack(string choreId, string parentId, string note, DateTimeOffset now) =>
        Change(choreId, item => item.Status == ItemStatus.Waiting
            ? item with { Status = ItemStatus.SentBack, DecidedAt = now, DecidedBy = parentId, Note = note }
            : item);

    /// <summary>A parent saw it done in person, so nothing needs to be sent.</summary>
    public KidDay MarkDone(string choreId, string parentId, DateTimeOffset now) =>
        Change(choreId, item => item.Status != ItemStatus.Approved
            ? item with { Status = ItemStatus.Approved, DecidedAt = now, DecidedBy = parentId, Note = null }
            : item);

    /// <summary>Takes back <see cref="MarkDone"/>, as long as the kid had never sent it.</summary>
    public KidDay UndoDone(string choreId) =>
        Change(choreId, item => item is { Status: ItemStatus.Approved, SentAt: null }
            ? item with { Status = ItemStatus.ToDo, DecidedAt = null, DecidedBy = null }
            : item);

    private KidDay Change(string choreId, Func<DayItem, DayItem> change)
    {
        var items = Items.Select(i => i.ChoreId == choreId ? change(i) : i).ToList();
        return items.SequenceEqual(Items) ? this : this with { Items = items };
    }
}
