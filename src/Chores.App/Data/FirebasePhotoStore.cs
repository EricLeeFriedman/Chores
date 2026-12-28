using Android.Gms.Extensions;
using Chores.Core.Data;
using Firebase.Storage;

namespace Chores.App.Data;

/// <summary>Keeps the photos in Firebase Storage. The server deletes them after two weeks.</summary>
public sealed class FirebasePhotoStore : IPhotoStore
{
    private const long MaxBytes = 5 * 1024 * 1024;

    public Task<string> SaveAsync(string kidId, byte[] jpeg) => Task.Run(async () =>
    {
        var photoId = Guid.NewGuid().ToString("N");
        using var metadata = new StorageMetadata.Builder().SetContentType("image/jpeg").Build();
        await Photo(kidId, photoId).PutBytes(jpeg, metadata).AsAsync();
        return photoId;
    });

    public Task<byte[]?> FindAsync(string kidId, string photoId) => Task.Run(async () =>
    {
        try
        {
            using var jpeg = await Photo(kidId, photoId).GetBytes(MaxBytes).AsAsync<Java.Lang.Object>();
            return jpeg.ToArray<byte>();
        }
        catch (StorageException e) when (e.ErrorCode == StorageException.ErrorObjectNotFound)
        {
            return null;
        }
    });

    private static StorageReference Photo(string kidId, string photoId) =>
        Cloud.Storage.Reference.Child($"proofs/{kidId}/{photoId}");
}
