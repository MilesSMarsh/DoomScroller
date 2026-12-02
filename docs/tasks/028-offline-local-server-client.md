# 028 — Offline local server client for the browser build

**Owner:** gameplay-engineer
**Size:** S
**Status:** approved
**GDD:** none (Miles request: offline WebGL demo for itch.io; the iOS game keeps the server, #semester-scope Must 3 unchanged)
**Depends on:** none

## Goal
The browser build plays the whole game with no server: the profile is saved in the
browser and kept after a page reload, feed fights resolve on the device, and the
connection-lost screen never appears. The iOS build behaves exactly as it does now.

## Acceptance criteria
- [ ] New `Network/LocalServerClient.cs` (namespace `DoomScroller.Network`) implements
      `IServerClient` with no network calls:
      - `SignInAsync` → true; `IsSignedIn` true; `PlayerId` a fixed local id (e.g. `"local"`).
      - `LoadProfileAsync` → status 200. No stored profile → `IsNew = true`, `Json = null`,
        revision 0. Stored profile → `IsNew = false`, the stored JSON, its revision.
        `ServerTimeUtc` = device UTC from an injected clock, round-trip ISO format
        that `ProfileController.ApplyServerTime` parses.
      - `SaveProfileAsync(json, baseRevision)` → stores the JSON, revision + 1, returns
        status 200 with that JSON (echoed back, so `OnServerProfileApplied` changes
        nothing), the new revision and device UTC. Never returns 409 (one writer).
      - `CommitFightAsync` → status 400 with an `Error` saying the fight resolves on the
        device. This uses the existing `CombatResolutionView` fallback
        (`CombatResolver.ResolveEncounter` → `CombatSimulator`, device `System.Random`
        seed, local defeat penalty and Revive use), so no view changes.
      - `GetPendingFightAsync` → status 200, `HasPending = false` (anything other than an
        Ok response makes `EncounterFlowController` raise connection lost).
      - `AcknowledgeFightAsync` → true. `SendAsync` → status 200, empty body.
- [ ] Storage sits behind a small interface (e.g. `ILocalProfileStore`: get/set JSON and
      revision) so tests use an in-memory fake; the runtime one uses PlayerPrefs with its
      own keys (not the `PlayerPrefsCredentialStore` keys) and calls `PlayerPrefs.Save()`
      after every write, because on WebGL PlayerPrefs only reach browser storage
      (IndexedDB) when saved.
- [ ] A stored profile that `JsonUtility.FromJson<SaveData>` can't parse logs a warning
      and loads as new (`IsNew = true`), rather than failing.
- [ ] A storage write that throws logs a warning and still returns 200 (the
      connection-lost screen has no Retry that could help offline).
- [ ] `ServerSession` picks the client: `LocalServerClient` when `UNITY_WEBGL` or the
      scripting define `DOOMSCROLLER_OFFLINE` is set, otherwise `ServerClient.CreateDefault()`
      as now. It logs `[Server] Offline mode: local profile` once. With neither symbol it
      behaves exactly as today (no iOS change). `DOOMSCROLLER_OFFLINE` lets
      Miles test offline play in the Editor without switching platform.
- [ ] Time away is credited: a profile saved at reduced current max HP, loaded again
      N regen intervals later (injected clock), regenerates the same amount as the
      server's `ProfileService.ApplyRegen` rule (10 HP / 30 s, capped at true max). If
      `PlayerHealth` already credits elapsed time from `healthLastRegenUtcTicks` on load,
      no regen code is added to the local client; otherwise mirror the server rule.
- [ ] EditMode tests `Assets/Tests/EditMode/LocalServerClientTests.cs` (in-memory store,
      fixed clock): new → save → load round-trips the JSON and revision; save never 409s
      whatever `baseRevision`; pending is Ok with no fight; commit returns 400; ack true;
      corrupt stored JSON loads as new; `ProfileSync.LoadAsync` + save against the local
      client never raises `ConnectionLost`; a feed fight through `ServerFightService.CommitAsync`
      returns 400 (fallback path) with no connection lost; the regen case above.
- [ ] Existing EditMode suite still passes (`tools/run-editmode-tests.sh`).
- [ ] (manual, Miles) In the Editor with `DOOMSCROLLER_OFFLINE` added (Project Settings >
      Player > Scripting Define Symbols) and the dev server stopped: Play reaches the feed,
      a fight plays and its loss penalty applies, equipping an item then stopping and
      pressing Play again keeps it, and the "Can't reach the server" screen never shows.
      Remove the define afterwards.

## Context
- Memory: memory/systems.md (Save and persistence, Server move, Combat)
- May read: `Assets/Scripts/Network/`, `Assets/Scripts/Inventory/ProfileSync.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Scripts/Progression/PlayerHealth.cs`,
  `Assets/Scripts/Progression/SaveData.cs`, `Assets/Scripts/Encounters/ServerFightService.cs`,
  `Assets/Scripts/Encounters/CombatResolutionView.cs` (the 400 fallback in `ServerPlayFight`),
  `Assets/Scripts/Encounters/EncounterFlowController.cs` (`CheckPendingFightAsync`),
  `Server/src/DoomScroller.Server/Profile.cs` (`ApplyRegen` only),
  `Assets/Tests/EditMode/ServerClientTests.cs`, `ProfileSyncTests.cs` (fake style)
- May write: `Assets/Scripts/Network/LocalServerClient.cs`, `Assets/Scripts/Network/`
  (store interface + PlayerPrefs store, `ServerSession.cs`), their `.meta` files,
  `Assets/Tests/EditMode/LocalServerClientTests.cs` (+ `.meta`)

## Out of scope
- The WebGL build itself (029). Any server change. Resolving fights inside the local
  client (the existing device fallback already does it). Cross-device or cloud saves,
  sign-in, migrating a browser save to the server. Changing what the connection-lost
  screen looks like.

## Notes
- Client code has no `Task.Run`/threads today; keep it that way (WebGL is single-threaded).
  Return completed tasks (`Task.FromResult`); no `Task.Delay`.
- The 400 fallback logs `[ServerFight] Commit rejected, resolving on device` once per
  fight; acceptable offline (release builds don't show the console).
- Browser storage is per browser and per itch page; clearing site data starts a new game.
- Approved for merge (Miles, 2026-12-02).
