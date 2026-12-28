namespace Chores.Core.Model;

public enum ItemStatus
{
    ToDo,
    Waiting,
    SentBack,
    Approved,
}

/// <summary>
/// One chore on one day. The chore's settings are copied in, so editing or removing a chore
/// later never rewrites the record of past days.
/// </summary>
public sealed record DayItem
{
    public required string ChoreId { get; init; }
    public required string Name { get; init; }
    public bool NeedsPhoto { get; init; }
    public TimeOnly? Deadline { get; init; }
    public IReadOnlyList<string> Examples { get; init; } = [];

    public ItemStatus Status { get; init; }
    public DateTimeOffset? SentAt { get; init; }
    public string? PhotoId { get; init; }
    public DateTimeOffset? DecidedAt { get; init; }

    /// <summary>The parent who approved it or sent it back.</summary>
    public string? DecidedBy { get; init; }

    /// <summary>What the parent said needs fixing.</summary>
    public string? Note { get; init; }

    public bool IsLate => Deadline is { } deadline && SentAt is { } sent && TimeOnly.FromDateTime(sent.DateTime) > deadline;

    /// <summary>Nobody has sent or decided anything yet.</summary>
    internal bool IsUntouched => Status == ItemStatus.ToDo && SentAt is null;

    internal static DayItem From(Chore chore) => new()
    {
        ChoreId = chore.Id,
        Name = chore.Name,
        NeedsPhoto = chore.NeedsPhoto,
        Deadline = chore.Deadline,
        Examples = chore.Examples,
    };
}
