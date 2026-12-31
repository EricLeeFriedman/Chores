# Chores

A private Android app for one family. Each kid has a daily list of things to finish, a parent
approves each one, and the kid is **cleared** once everything is approved.

Kids join with a code that a parent makes in the app, and are known only by a first name or nickname.
Parents can join the same way, or sign in with Google if a parent added their Gmail address. Their data is shared through Firebase. Kids take photos live in the app, with no
way to pick one from the gallery. Parents set up the chores and the family in the app. The first
parent is added by hand: a document in the `people` collection with their Gmail address as its ID, a
`name`, and the `role` `parent`.

**Try it with a sample family** on the sign-in screen opens a made-up family that only exists on the
phone. Google's reviewers use it, because they can't join the real one.

## Rules for the code

- **.NET MAUI**, Android only.
- **Nothing blocks the UI thread.** No network, storage, loading or image work happens there.
  Screens only talk to `IFamilyStore`, whose implementations do their work on other threads.
- **Fast, bug-free and simple.** The rules live in `Chores.Core`, which has no Android code, so
  tests can cover them. Tests run on every pull request before the app is built.
- This repository is public. No secrets, family names, email addresses or photos go in it.

## Layout

| Folder | What's in it |
|---|---|
| `src/Chores.Core` | Chore schedules, approvals, scores and the logic behind each screen |
| `src/Chores.App` | The screens and Android code |
| `backend` | The Firebase side: who can see and change what, the daily list, notifications and photo cleanup |
| `tests/phone` | Walks through the real app on an emulator |
| `tests/Chores.Core.Tests` | Tests for `Chores.Core` |

## Build and test

Needs the .NET 11 SDK and `dotnet workload install maui-android`.

```
dotnet test --project tests/Chores.Core.Tests
dotnet build src/Chores.App -t:Run
```

The app then connects to Firebase's emulators, which hold a made-up family. Start them first, in
`backend`, after `npm install` there and in `functions`:

```
npm run emulators
npm run seed
```

To connect to the real family instead, put `google-services.json` in `src/Chores.App`.

Every pull request runs the tests, builds the app and walks through it on an emulator. Every merge
to `main` then updates Firebase, publishes a signed install file under **Releases** and sends the
same version to the internal testing track on Google Play, which updates the family's phones.
`backend/allow-github.sh` set up that access.

Signing needs three repository secrets: `ANDROID_KEYSTORE` (the key file, base64),
`ANDROID_KEYSTORE_PASSWORD` and `GOOGLE_SERVICES_JSON` (the contents of `google-services.json`).
