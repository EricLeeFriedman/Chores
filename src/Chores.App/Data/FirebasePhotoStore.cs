using Android.Gms.Extensions;
using Chores.Core.Data;
using Firebase.Storage;

namespace Chores.App.Data;

/// <summary>Keeps the photos in Firebase Storage. The server deletes what kids send after two weeks.</summary>
public sealed class FirebasePhotoStore : IPhotoStore
{
    private const string Examples = "examples";
    private const long MaxBytes = 5 * 1024 * 1024;

    public Task<string> SaveAsync(string kidId, byte[] jpeg) => SaveAsync(jpeg, Proofs(kidId));

    public Task<byte[]?> FindAsync(string kidId, string photoId) => FindAsync($"{Proofs(kidId)}/{photoId}");

    public Task<string> SaveExampleAsync(byte[] jpeg) => SaveAsync(jpeg, Examples);

    public Task<byte[]?> FindExampleAsync(string photoId) => FindAsync($"{Examples}/{photoId}");

    private static string Proofs(string kidId) => $"proofs/{kidId}";

    private static Task<string> SaveAsync(byte[] jpeg, string folder) => Task.Run(async () =>
    {
        var photoId = Guid.NewGuid().ToString("N");
        using var metadata = new StorageMetadata.Builder().SetContentType("image/jpeg").Build();
        await Cloud.Storage.Reference.Child($"{folder}/{photoId}").PutBytes(jpeg, metadata).AsAsync();
        return photoId;
    });

    private static Task<byte[]?> FindAsync(string path) => Task.Run(async () =>
    {
        try
        {
            using var jpeg = await Cloud.Storage.Reference.Child(path).GetBytes(MaxBytes).AsAsync<Java.Lang.Object>();
            return jpeg.ToArray<byte>();
        }
        catch (StorageException e) when (e.ErrorCode == StorageException.ErrorObjectNotFound)
        {
            return null;
        }
    });
}
