# 025 — Client signs in with the platform account and links the install

**Owner:** gameplay-engineer
**Size:** M
**Status:** on-hold
**GDD:** docs/gdd/GDD.md#technical-strategy (Game Center sign-in), #persistence-and-save-rules, #semester-scope (Must 3: backend and persistence)
**Depends on:** 024

## Goal
At launch the game signs in with the player's platform account when one is available,
so their profile follows the account; a player who has been playing by install id keeps
that profile when they first sign in.

## Acceptance criteria
- [ ] New `IPlatformSignIn` in `Assets/Scripts/Network/` (namespace
      `DoomScroller.Network`): `Kind`, `IsAvailable`, and an async call returning a
      credential for `/auth/platform` or a failure. Implementations: `NullPlatformSignIn`
      (Editor default, always unavailable) and `DevPlatformSignIn` (Editor only, fixed
      platform id from `ServerSettings`, kind `dev`). The native ones are 026.
- [ ] `ServerClient` sign-in order: platform credential first → `POST /auth/platform`
      with the current token if one is stored (so an install-id player gets linked, not
      reset); store token, player id and the linked kind in the credential store.
      `PlayerPrefsCredentialStore` gets a `LinkedPlatform` key.
- [ ] Fallback: if platform sign-in is unavailable or fails and the device has never
      been linked, use `/auth/anonymous` as today. If the device has been linked, never
      fall back to anonymous: use the stored token if still valid, otherwise sign-in
      fails (the profile load then raises `ConnectionLost`, as in 013).
- [ ] A `switched` response (platform account belongs to another player) replaces the
      stored player id and token before `ProfileController` loads the profile; startup
      order stays sign-in → `LoadProfile`.
- [ ] The 401 re-sign-in path in `SendAsync` uses the same order (platform first).
- [ ] EditMode tests with fake transport and fake `IPlatformSignIn`: never-linked install
      with platform available sends its current token and stores the link; reinstall
      (empty store) with platform available gets the server's existing player; platform
      unavailable + never linked → anonymous; platform fails + linked + token rejected →
      sign-in fails and no anonymous call is made; `switched` replaces player id and token.
- [ ] Existing `ServerClientTests` and `ProfileSyncTests` still pass.
- [ ] (manual, Miles) With the dev server running (`PLATFORM_AUTH_DEV=true`) and
      `DevPlatformSignIn` selected in `ServerSettings`: play, gain gold, delete the
      `prefs` file in `~/.config/unity3d/DefaultCompany/DoomScroller/`, play again;
      the gold is still there and the server logs the same player id.

## Context
- Memory: memory/systems.md (Server move; Save and persistence)
- May read: `Assets/Scripts/Network/` (all), `Inventory/ProfileController.cs` (startup
  and `ConnectionLost` only), `Assets/Tests/EditMode/ServerClientTests.cs`,
  `ProfileSyncTests.cs`, the `/auth/platform` contract in
  `Server/src/DoomScroller.Server/` from 024
- May write: `Assets/Scripts/Network/` (`ServerClient.cs`, `IServerClient.cs`,
  `PlayerPrefsCredentialStore.cs`, `ServerSession.cs`, `ServerSettings.cs`, new
  `IPlatformSignIn.cs`, `NullPlatformSignIn.cs`, `DevPlatformSignIn.cs` + `.meta`s),
  `Assets/Tests/EditMode/ServerClientTests.cs` or a new `PlatformSignInTests.cs`

## Out of scope
- Native Game Center plugin (026), any sign-in UI or account screen,
  account deletion, signing out or switching accounts in-game.

## Notes
- Platform sign-in can be slow (Game Center shows its own UI). Give it a timeout from
  `ServerSettings`; on timeout treat it as unavailable/failed under the rules above.
- Question for Miles: is platform sign-in required to play? The plan lets a player who declines Game Center play anonymously (and lose progress on reinstall). Requiring it would block play with a sign-in prompt instead. (answered below)
  - Answered (Miles, 2026-11-16): sign in mandatory
- On hold (Miles, 2026-12-02): server deploy (031–034) goes first; account sign-in waits until after the testing phase.
- Superseded (Miles, 2026-12-06): accounts are now username + password on our server (038–041, iOS and web). Game Center returns later as an extra iOS-only sign-in method linking to the same player; rewrite this spec against 038's `accounts` model before building.
