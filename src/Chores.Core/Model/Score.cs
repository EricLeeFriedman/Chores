namespace Chores.Core.Model;

/// <summary>How many of the chores that counted were done.</summary>
public readonly record struct Score(int Done, int Total)
{
    public const int UnlockPercent = 90;
    public const int UnlockWindowDays = 30;

    /// <summary>Rounded down, so 89.9% never shows as 90%. Null when nothing has counted yet.</summary>
    public int? Percent => Total == 0 ? null : Done * 100 / Total;

    public bool IsUnlocked => Percent >= UnlockPercent;

    /// <summary>
    /// Scores the days that are over. A chore still waiting for a parent is left out until it is
    /// decided, so a kid never loses points because nobody has looked yet.
    /// </summary>
    public static Score Of(IEnumerable<KidDay> days, DateOnly today)
    {
        var done = 0;
        var total = 0;

        foreach (var item in days.Where(d => d.Date < today && !d.Excused).SelectMany(d => d.Items))
        {
            if (item.Status == ItemStatus.Waiting)
            {
                continue;
            }

            total++;
            if (item.Status == ItemStatus.Approved)
            {
                done++;
            }
        }

        return new Score(done, total);
    }

    /// <summary>The start of the Monday-to-Sunday week that <paramref name="date"/> is in.</summary>
    public static DateOnly MondayOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public static Score OfWeek(IEnumerable<KidDay> days, DateOnly monday, DateOnly today) =>
        Of(days.Where(d => d.Date >= monday && d.Date < monday.AddDays(7)), today);

    /// <summary>The rolling score that decides whether privileges are unlocked.</summary>
    public static Score OfUnlockWindow(IEnumerable<KidDay> days, DateOnly today) =>
        Of(days.Where(d => d.Date >= today.AddDays(-UnlockWindowDays)), today);
}
