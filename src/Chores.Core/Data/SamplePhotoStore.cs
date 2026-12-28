using System.Collections.Concurrent;

namespace Chores.Core.Data;

/// <summary>Keeps photos in memory until the app closes, to go with <see cref="SampleFamilyStore"/>.</summary>
public sealed class SamplePhotoStore : IPhotoStore
{
    private readonly ConcurrentDictionary<string, byte[]> _photos = new();

    public Task<string> SaveAsync(byte[] jpeg, CancellationToken cancel = default)
    {
        var id = Guid.NewGuid().ToString("N");
        _photos[id] = jpeg;
        return Task.FromResult(id);
    }

    public Task<byte[]?> FindAsync(string photoId, CancellationToken cancel = default) =>
        Task.FromResult(_photos.GetValueOrDefault(photoId));
}
