namespace Chores.Core.Data;

/// <summary>
/// The photos kids send and the examples parents add, as JPEGs. Like <see cref="IFamilyStore"/>, it does all its work off the
/// calling thread, but it needs a connection and throws without one.
/// </summary>
public interface IPhotoStore
{
    /// <summary>Stores a photo a kid took and returns its id.</summary>
    Task<string> SaveAsync(string kidId, byte[] jpeg);

    /// <summary>The photo, or null once it has been deleted.</summary>
    Task<byte[]?> FindAsync(string kidId, string photoId);

    /// <summary>Stores an example of what done looks like and returns its id.</summary>
    Task<string> SaveExampleAsync(byte[] jpeg);

    Task<byte[]?> FindExampleAsync(string photoId);
}
