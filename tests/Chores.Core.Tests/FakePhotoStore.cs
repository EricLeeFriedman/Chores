using Chores.Core.Data;

namespace Chores.Core.Tests;

internal sealed class FakePhotoStore : IPhotoStore
{
    private const string Examples = "examples";

    private readonly Dictionary<(string KidId, string PhotoId), byte[]> _photos = [];

    public Task<string> SaveAsync(string kidId, byte[] jpeg)
    {
        var id = $"photo{_photos.Count}";
        _photos[(kidId, id)] = jpeg;
        return Task.FromResult(id);
    }

    public Task<byte[]?> FindAsync(string kidId, string photoId) =>
        Task.FromResult(_photos.GetValueOrDefault((kidId, photoId)));

    /// <summary>Makes the next example fail to store, like a lost connection.</summary>
    public bool FailOnce { get; set; }

    public Task<string> SaveExampleAsync(byte[] jpeg)
    {
        if (FailOnce)
        {
            FailOnce = false;
            throw new IOException("No connection");
        }

        return SaveAsync(Examples, jpeg);
    }

    public Task<byte[]?> FindExampleAsync(string photoId) => FindAsync(Examples, photoId);
}
