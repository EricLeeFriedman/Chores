namespace Chores.Core.Model;

public enum Role
{
    Kid,
    Parent,
}

/// <param name="Id">A parent's Gmail address if they sign in with Google, or else random.</param>
public sealed record Person(string Id, string Name, Role Role)
{
    public string? Email => Id.Contains('@') ? Id : null;
}
