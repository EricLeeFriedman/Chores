namespace Chores.Core.Data;

/// <summary>
/// The time at home. Days start and end by it wherever a phone is, just as they do in the backend.
/// </summary>
public sealed class FamilyClock : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
}
