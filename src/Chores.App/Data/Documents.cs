using System.Globalization;
using Android.Runtime;
using Chores.Core.Model;
using Firebase;
using Firebase.Firestore;

namespace Chores.App.Data;

/// <summary>Converts between Firestore documents and the app's model. backend/firestore.rules lists the fields.</summary>
internal static class Documents
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm";

    public static string ToText(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static string ItemId(DateOnly date, string choreId) => $"{ToText(date)}_{choreId}";

    public static Person ToPerson(this DocumentSnapshot person) =>
        new(person.Id, person.GetString("name")!, person.GetString("role") == "parent" ? Role.Parent : Role.Kid);

    public static Chore ToChore(this DocumentSnapshot chore) => new()
    {
        Id = chore.Id,
        KidId = chore.GetString("kidId")!,
        Name = chore.GetString("name")!,
        Days = (Weekdays)(long)chore.GetLong("days")!,
        OnlyOn = chore.GetString("onlyOn") is { } date ? ToDate(date) : null,
        NeedsPhoto = (bool)chore.GetBoolean("needsPhoto")!,
        Deadline = ToDeadline(chore),
        Paused = (bool)chore.GetBoolean("paused")!,
        Examples = ToExamples(chore),
    };

    public static Dictionary<string, Java.Lang.Object> ToFields(Chore chore) => new()
    {
        ["kidId"] = chore.KidId!,
        ["name"] = chore.Name!,
        ["days"] = (int)chore.Days,
        ["onlyOn"] = (chore.OnlyOn is { } date ? ToText(date) : null)!,
        ["needsPhoto"] = chore.NeedsPhoto,
        ["deadline"] = chore.Deadline?.ToString(TimeFormat, CultureInfo.InvariantCulture)!,
        ["paused"] = chore.Paused,
        ["examples"] = new JavaList<string>(chore.Examples),
    };

    /// <summary>Groups items into days, with what is due first at the top.</summary>
    public static IReadOnlyList<KidDay> ToDays(IEnumerable<DocumentSnapshot> items, TimeZoneInfo zone) =>
    [
        .. from item in items
           group item by (KidId: item.GetString("kidId")!, Date: item.GetString("date")!) into day
           orderby day.Key.Date
           select new KidDay
           {
               KidId = day.Key.KidId,
               Date = ToDate(day.Key.Date),
               Excused = day.All(i => (bool)i.GetBoolean("excused")!),
               Items = [.. day.Select(i => ToItem(i, zone)).OrderBy(i => i.Deadline ?? TimeOnly.MaxValue).ThenBy(i => i.Name)],
           },
    ];

    /// <summary>The fields to write after a kid sends an item or a parent decides on it.</summary>
    public static Dictionary<string, Java.Lang.Object> ToChange(DayItem item)
    {
        var fields = new Dictionary<string, Java.Lang.Object>
        {
            ["status"] = ToText(item.Status)!,
            ["decidedBy"] = item.DecidedBy!,
            ["note"] = item.Note!,
        };

        // Times come from the server, so a wrong clock on the phone doesn't matter.
        if (item.Status == ItemStatus.Waiting)
        {
            fields["sentAt"] = FieldValue.ServerTimestamp();
            fields["photoId"] = item.PhotoId!;
            fields["decidedAt"] = null!;
        }
        else
        {
            fields["decidedAt"] = item.Status == ItemStatus.ToDo ? null! : FieldValue.ServerTimestamp();
        }

        return fields;
    }

    private static DayItem ToItem(DocumentSnapshot item, TimeZoneInfo zone) => new()
    {
        ChoreId = item.GetString("choreId")!,
        Name = item.GetString("name")!,
        NeedsPhoto = (bool)item.GetBoolean("needsPhoto")!,
        Deadline = ToDeadline(item),
        Examples = ToExamples(item),
        Status = Enum.Parse<ItemStatus>(item.GetString("status")!, ignoreCase: true),
        SentAt = ToTime(item, "sentAt", zone),
        PhotoId = item.GetString("photoId"),
        DecidedAt = ToTime(item, "decidedAt", zone),
        DecidedBy = item.GetString("decidedBy"),
        Note = item.GetString("note"),
    };

    private static DateOnly ToDate(string date) => DateOnly.ParseExact(date, DateFormat, CultureInfo.InvariantCulture);

    private static TimeOnly? ToDeadline(DocumentSnapshot document) =>
        document.GetString("deadline") is { } time ? TimeOnly.ParseExact(time, TimeFormat, CultureInfo.InvariantCulture) : null;

    private static IReadOnlyList<string> ToExamples(DocumentSnapshot document)
    {
        using var ids = document.Get("examples");
        return ids is null ? [] : [.. new JavaList<string>(ids.Handle, JniHandleOwnership.DoNotTransfer).OfType<string>()];
    }

    // Until the server has set a time, Firestore estimates it.
    private static DateTimeOffset? ToTime(DocumentSnapshot item, string field, TimeZoneInfo zone) =>
        item.GetTimestamp(field, DocumentSnapshot.ServerTimestampBehavior.Estimate!) is { } time
            ? TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(time.Seconds), zone)
            : null;

    private static string ToText(ItemStatus status) => status switch
    {
        ItemStatus.Waiting => "waiting",
        ItemStatus.SentBack => "sentBack",
        ItemStatus.Approved => "approved",
        _ => "toDo",
    };
}
