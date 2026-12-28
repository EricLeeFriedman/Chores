# Chores

A private Android app for one family. Each kid has a daily list of things to finish, a parent
approves each one, and the kid is **cleared** once everything is approved.

The app currently runs on a made-up family held in memory. Photos are taken live
in the app, with no way to pick one from the gallery. Sign-in, shared data and notifications are
not connected yet.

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

Every pull request runs the tests, builds the app and walks through it on an emulator. Every merge
to `main` then publishes a signed install file under **Releases**. Signing needs two repository
secrets: `ANDROID_KEYSTORE` (the key file, base64) and `ANDROID_KEYSTORE_PASSWORD`.
