using Chores.Core.Data;

namespace Chores.Core.Tests;

internal sealed class FakePhotoStore : IPhotoStore
{
    private readonly Dictionary<(string KidId, string PhotoId), byte[]> _photos = [];

    public Task<string> SaveAsync(string kidId, byte[] jpeg)
    {
        var id = $"photo{_photos.Count}";
        _photos[(kidId, id)] = jpeg;
        return Task.FromResult(id);
    }

    public Task<byte[]?> FindAsync(string kidId, string photoId) =>
        Task.FromResult(_photos.GetValueOrDefault((kidId, photoId)));
}
