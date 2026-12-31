using System.Collections.Concurrent;

namespace Chores.Core.Data;

/// <summary>Photos that are gone once the app closes.</summary>
public sealed class MemoryPhotoStore : IPhotoStore
{
    private readonly ConcurrentDictionary<string, byte[]> _photos = [];

    public Task<string> SaveAsync(string kidId, byte[] jpeg) => SaveExampleAsync(jpeg);

    public Task<byte[]?> FindAsync(string kidId, string photoId) => FindExampleAsync(photoId);

    public Task<string> SaveExampleAsync(byte[] jpeg)
    {
        var id = Guid.NewGuid().ToString("N");
        _photos[id] = jpeg;
        return Task.FromResult(id);
    }

    public Task<byte[]?> FindExampleAsync(string photoId) => Task.FromResult(_photos.GetValueOrDefault(photoId));
}
