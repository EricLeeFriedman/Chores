using Android.Gms.Extensions;
using AndroidX.Credentials;
using Chores.Core.Model;
using Firebase.Auth;
using Firebase.Firestore;
using Google.Android.Libraries.Identity.GoogleId;
using Java.Util.Concurrent;
using Activity = Android.App.Activity;

namespace Chores.App.Data;

/// <summary>Signing in with Google, and finding out who in the family that is.</summary>
public sealed class Account
{
    public Task<bool> IsTestAsync() => Task.Run(() => Cloud.IsTest);

    /// <summary>
    /// Who is signed in, or null if nobody is. Works without a connection after the first time.
    /// </summary>
    /// <exception cref="NotInFamilyException">A parent hasn't added this account.</exception>
    public Task<Person?> FindPersonAsync() => Task.Run(async () =>
    {
        if (Cloud.Auth.CurrentUser?.Email is not { } email)
        {
            return null;
        }

        var person = Cloud.Firestore.Collection("people").Document(email);
        try
        {
            var saved = await person.Get(Source.Cache!).AsAsync<DocumentSnapshot>();

            // Good enough to open the app with. Also check for next time.
            _ = CheckAsync(person);
            return saved.ToPerson();
        }
        catch (FirebaseFirestoreException)
        {
            // This phone hasn't seen this person before.
        }

        try
        {
            return (await person.Get(Source.Server!).AsAsync<DocumentSnapshot>()).ToPerson();
        }
        catch (FirebaseFirestoreException e) when (e.GetCode() == FirebaseFirestoreException.Code.PermissionDenied)
        {
            Cloud.Auth.SignOut();
            throw new NotInFamilyException(email);
        }
    });

    /// <summary>Fetches the latest about someone, and signs them out if a parent has removed them.</summary>
    private static async Task CheckAsync(DocumentReference person)
    {
        try
        {
            await person.Get(Source.Server!).AsAsync<DocumentSnapshot>();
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

public sealed class NotInFamilyException(string email) : Exception($"{email} is not in the family.")
{
    public string Email => email;
}
