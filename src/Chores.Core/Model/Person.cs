namespace Chores.Core.Model;

public enum Role
{
    Kid,
    Parent,
}

public sealed record Person(string Id, string Name, Role Role);
