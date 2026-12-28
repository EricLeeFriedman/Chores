using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Storage;

namespace Chores.App.Data;

/// <summary>
/// The connection to Firebase, set up from google-services.json. First use reads from disk, so
/// only touch it from a background thread.
/// </summary>
internal static class Cloud
{
    /// <summary>How the Android emulator reaches the computer it runs on.</summary>
    private const string Computer = "10.0.2.2";

    private const long PhotoTimeoutMilliseconds = 30_000;

    static Cloud()
    {
        Auth = FirebaseAuth.Instance;
        Firestore = FirebaseFirestore.Instance;
        Storage = FirebaseStorage.Instance;
        Storage.MaxUploadRetryTimeMillis = PhotoTimeoutMilliseconds;
        Storage.MaxDownloadRetryTimeMillis = PhotoTimeoutMilliseconds;

        // Firebase reserves "demo-" for projects that only exist in its emulators.
        IsTest = FirebaseApp.Instance.Options.ProjectId?.StartsWith("demo-", StringComparison.Ordinal) == true;
        if (IsTest)
        {
            Auth.UseEmulator(Computer, 9099);
            Firestore.UseEmulator(Computer, 8080);
            Storage.UseEmulator(Computer, 9199);
        }
    }

    public static FirebaseAuth Auth { get; }

    public static FirebaseFirestore Firestore { get; }

    public static FirebaseStorage Storage { get; }

    /// <summary>True when connected to emulators holding a made-up family.</summary>
    public static bool IsTest { get; }
}
