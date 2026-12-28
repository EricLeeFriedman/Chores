using System.Globalization;
using Chores.Core.Model;

namespace Chores.Core.ViewModels;

/// <summary>A chore as the kid sees it in today's list.</summary>
public sealed record ChoreRow(string ChoreId, string Name, string Detail, ItemStatus Status, bool NeedsPhoto, IReadOnlyList<string> Examples)
{
    public static ChoreRow From(DayItem item) => new(item.ChoreId, item.Name, Describe(item), item.Status, item.NeedsPhoto, item.Examples);

    /// <summary>Shown in the circle, so the status never depends on color alone.</summary>
    public string Symbol => Status switch
    {
        ItemStatus.Waiting => "…",
        ItemStatus.SentBack => "!",
        ItemStatus.Approved => "✓",
        _ => "",
    };

    private static string Describe(DayItem item) => item.Status switch
    {
        ItemStatus.Waiting => $"Waiting for approval, sent {Clock(item.SentAt)}",
        ItemStatus.SentBack => $"Try again: {item.Note}",
        ItemStatus.Approved => $"Approved {Clock(item.DecidedAt)}",
        _ => (item.Deadline, item.NeedsPhoto) switch
        {
            ({ } due, true) => $"Due by {Clock(due)}. Photo needed",
            ({ } due, false) => $"Due by {Clock(due)}",
            (null, true) => "Photo needed",
            (null, false) => "No photo needed",
        },
    };

    internal static string Clock(DateTimeOffset? time) => time is { } t ? Clock(TimeOnly.FromDateTime(t.DateTime)) : "";

    internal static string Clock(TimeOnly time) => time.ToString("h:mm tt", CultureInfo.InvariantCulture);
}
