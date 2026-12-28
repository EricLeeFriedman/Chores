namespace Chores.Core.Data;

/// <summary>
/// The family's photos, as JPEGs. Like <see cref="IFamilyStore"/>, it does all its work off the
/// calling thread.
/// </summary>
public interface IPhotoStore
{
    /// <summary>Stores a photo and returns its id.</summary>
    Task<string> SaveAsync(byte[] jpeg, CancellationToken cancel = default);

    /// <summary>The photo, or null once it has been deleted.</summary>
    Task<byte[]?> FindAsync(string photoId, CancellationToken cancel = default);
}
