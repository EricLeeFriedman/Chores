using Android.App;
using Android.Gms.Extensions;
using Android.Runtime;
using Firebase.Firestore;
using Firebase.Installations;
using Firebase.Messaging;
using Application = Android.App.Application;
using Log = Android.Util.Log;

namespace Chores.App.Data;

/// <summary>This phone, as a place the server sends one person's notifications to.</summary>
internal static class Phone
{
    /// <summary>Also named in AndroidManifest.xml, which is how notifications find it.</summary>
    private const string Channel = "chores";

    private static readonly TimeSpan ForgetTimeout = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Asks to show notifications if needed, then registers the phone. Do this each time the app
    /// opens, because Firebase sometimes changes a phone's id.
    /// </summary>
    public static async void Register(string personId)
    {
        try
        {
            await Permissions.RequestAsync<Permissions.PostNotifications>();
            await Task.Run(async () =>
            {
                using var channel = new NotificationChannel(Channel, "Chores", NotificationImportance.High);
                ((NotificationManager)Application.Context.GetSystemService(Android.Content.Context.NotificationService)!)
                    .CreateNotificationChannel(channel);

                if (!Cloud.IsTest)
                {
                    await FirebaseMessaging.Instance.Register().AsAsync();
                    await (await FindAsync()).Set(new JavaDictionary<string, Java.Lang.Object>
                    {
                        ["personId"] = personId!,
                        ["seenAt"] = FieldValue.ServerTimestamp(),
                    }).AsAsync();
                }
            });
        }
        catch (Exception e)
        {
            // Usually no connection. The next time the app opens tries again.
            Log.Warn("Chores", $"This phone won't get notifications yet: {e.Message}");
        }
    }

    /// <summary>Stops notifications for whoever is signed in. Gives up quickly without a connection.</summary>
    public static Task ForgetAsync() => Task.Run(async () =>
    {
        if (Cloud.IsTest)
        {
            return;
        }

        try
        {
            await ForgetNowAsync().WaitAsync(ForgetTimeout);
        }
        catch (Exception e)
        {
            // The next person to sign in on this phone takes it over anyway.
            Log.Warn("Chores", $"This phone may still get notifications: {e.Message}");
        }

        static async Task ForgetNowAsync() => await (await FindAsync()).Delete().AsAsync();
    });

    private static async Task<DocumentReference> FindAsync()
    {
        var id = await FirebaseInstallations.Instance.GetId().AsAsync<Java.Lang.String>();
        return Cloud.Firestore.Collection("devices").Document(id.ToString());
    }
}
