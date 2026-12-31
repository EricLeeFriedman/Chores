using System.Security.Cryptography;

namespace Chores.Core.Data;

/// <summary>Codes that let one phone into the family. Letters and digits that look alike are left out.</summary>
public static class JoinCode
{
    private const string Characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int Length = 8;

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);

    public static string Create() => RandomNumberGenerator.GetString(Characters, Length);

    /// <summary>Splits a code in two, so it is easier to read out and type.</summary>
    public static string Format(string code) => $"{code[..(Length / 2)]}-{code[(Length / 2)..]}";

    /// <summary>What someone typed as a code, or null if it can't be one.</summary>
    public static string? Clean(string typed)
    {
        var code = string.Concat(typed.ToUpperInvariant().Where(char.IsAsciiLetterOrDigit));
        return code.Length == Length && code.All(Characters.Contains) ? code : null;
    }
}
