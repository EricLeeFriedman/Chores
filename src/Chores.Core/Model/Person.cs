namespace Chores.Core.Model;

public enum Role
{
    Kid,
    Parent,
}

/// <param name="Id">Their Gmail address if they can sign in with Google, or else random.</param>
public sealed record Person(string Id, string Name, Role Role)
{
    public string? Email => Id.Contains('@') ? Id : null;
}
