using Android.Gms.Extensions;
using Android.Runtime;
using AndroidX.Credentials;
using Chores.Core.Data;
using Chores.Core.Model;
using Firebase.Auth;
using Firebase.Firestore;
using Google.Android.Libraries.Identity.GoogleId;
using Java.Util.Concurrent;
using Activity = Android.App.Activity;

namespace Chores.App.Data;

/// <summary>Signing in with a parent's code, or with Google for parents, and finding out who in the family that is.</summary>
public sealed class Account
{
    public Task<bool> IsTestAsync() => Task.Run(() => Cloud.IsTest);

    /// <summary>
    /// Who is signed in, or null if nobody is. Works without a connection after the first time.
    /// </summary>
    /// <exception cref="NotInFamilyException">A parent hasn't added this account.</exception>
    public Task<Person?> FindPersonAsync() => Task.Run(async () =>
    {
        if (Cloud.Auth.CurrentUser is not { } user)
        {
            return null;
        }

        var id = user.Email;
        if (user.IsAnonymous)
        {
            // Without a membership, joining stopped halfway.
            var member = await GetAsync(Member(user));
            if (!member.Exists())
            {
                return null;
            }

            id = member.GetString("personId");
        }

        try
        {
            return (await GetAsync(Cloud.Firestore.Collection("people").Document(id!))).ToPerson();
        }
        catch (FirebaseFirestoreException e) when (e.GetCode() == FirebaseFirestoreException.Code.PermissionDenied)
        {
            var email = user.Email;
            await ForgetAsync(user);
            throw new NotInFamilyException(email);
        }
    });

    /// <summary>Deletes the sign-in too, so nothing is kept about an account that isn't in the family.</summary>
    private static async Task ForgetAsync(FirebaseUser user)
    {
        try
        {
            await user.Delete().AsAsync();
        }
        catch (Java.Lang.Exception e)
        {
            // Firebase only allows this soon after signing in.
            Android.Util.Log.Warn("Chores", $"The sign-in wasn't deleted: {e.Message}");
        }

        Cloud.Auth.SignOut();
    }

    /// <summary>The copy on this phone if there is one, or else the server's.</summary>
    private static async Task<DocumentSnapshot> GetAsync(DocumentReference document)
    {
        try
        {
            var saved = await document.Get(Source.Cache!).AsAsync<DocumentSnapshot>();
            if (saved.Exists())
            {
                // Good enough to open the app with. Also check for next time.
                _ = CheckAsync(document);
                return saved;
            }
        }
        catch (FirebaseFirestoreException)
        {
            // This phone hasn't seen it before.
        }

        return await document.Get(Source.Server!).AsAsync<DocumentSnapshot>();
    }

    private static DocumentReference Member(FirebaseUser user) => Cloud.Firestore.Collection("members").Document(user.Uid);

    /// <summary>Fetches the latest, and signs them out if a parent has removed them.</summary>
    private static async Task CheckAsync(DocumentReference document)
    {
        try
        {
            await document.Get(Source.Server!).AsAsync<DocumentSnapshot>();
        }
        catch (FirebaseFirestoreException e)
        {
            if (e.GetCode() == FirebaseFirestoreException.Code.PermissionDenied)
            {
                Cloud.Auth.SignOut();
            }
        }
    }

    /// <summary>Shows Google's account picker. False if the person closed it.</summary>
    public async Task<bool> SignInAsync(Activity activity)
    {
        var clientId = activity.Resources!.GetString(
            activity.Resources.GetIdentifier("default_web_client_id", "string", activity.PackageName));
        var request = new GetCredentialRequest.Builder()
            .AddCredentialOption(new GetSignInWithGoogleOption.Builder(clientId).Build())
            .Build();

        var picked = new PickedAccount();
        ICredentialManager.Create(activity)
            .GetCredentialAsync(activity, request, null, Executors.NewSingleThreadExecutor()!, picked);

        if (await picked.IdToken is not { } idToken)
        {
            return false;
        }

        await SignInAsync(idToken);
        return true;
    }

    /// <summary>Signs in as someone made up. Only the emulator accepts this.</summary>
    public Task SignInToTestAsync(string name) =>
        SignInAsync($$"""{"sub":"{{name}}","email":"{{name}}@example.com","email_verified":true}""");

    /// <summary>
    /// Joins the family as whoever a parent made the code for. False if the code is wrong, used or too old.
    /// </summary>
    public Task<bool> JoinAsync(string typed) => Task.Run(async () =>
    {
        var code = JoinCode.Clean(typed);
        if (code is null)
        {
            return false;
        }

        if (Cloud.Auth.CurrentUser is not { IsAnonymous: true })
        {
            await Cloud.Auth.SignInAnonymously().AsAsync();
        }

        var user = Cloud.Auth.CurrentUser!;
        var invite = Cloud.Firestore.Collection("codes").Document(code);
        var found = await invite.Get(Source.Server!).AsAsync<DocumentSnapshot>();
        if (!found.Exists())
        {
            return false;
        }

        try
        {
            using var membership = new JavaDictionary<string, Java.Lang.Object>
            {
                ["personId"] = found.GetString("personId")!,
                ["code"] = code!,
            };
            await Cloud.Firestore.Batch().Set(Member(user), membership).Delete(invite).Commit().AsAsync();
            return true;
        }
        catch (FirebaseFirestoreException e) when (e.GetCode() == FirebaseFirestoreException.Code.PermissionDenied)
        {
            // Too old, or another phone just used it.
            return false;
        }
    });

    /// <summary>True if this phone joined with a code, so signing in again takes a new one.</summary>
    public Task<bool> NeedsCodeToReturnAsync() => Task.Run(() => Cloud.Auth.CurrentUser?.IsAnonymous == true);

    public async Task SignOutAsync()
    {
        await Phone.ForgetAsync();
        await Task.Run(Cloud.Auth.SignOut);
    }

    private static Task SignInAsync(string idToken) =>
        Task.Run(() => Cloud.Auth.SignInWithCredential(GoogleAuthProvider.GetCredential(idToken, null)).AsAsync());

    private sealed class PickedAccount : Java.Lang.Object, ICredentialManagerCallback
    {
        private readonly TaskCompletionSource<string?> _idToken = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Proof from Google of who it is, or null if nobody was picked.</summary>
        public Task<string?> IdToken => _idToken.Task;

        public void OnResult(Java.Lang.Object? result)
        {
            try
            {
                _idToken.SetResult(GoogleIdTokenCredential.CreateFrom(((GetCredentialResponse)result!).Credential.Data).IdToken);
            }
            catch (Exception e)
            {
                _idToken.SetException(e);
            }
        }

        public void OnError(Java.Lang.Object e)
        {
            // Android hands over the error as a plain object, so its class name is all there is to go by.
            if (e.Class.SimpleName == "GetCredentialCancellationException")
            {
                _idToken.SetResult(null);
            }
            else
            {
                _idToken.SetException(new InvalidOperationException(e.ToString()));
            }
        }
    }
}

public sealed class NotInFamilyException(string? email) : Exception("Not in the family.")
{
    /// <summary>Null if the phone joined with a code.</summary>
    public string? Email => email;
}
