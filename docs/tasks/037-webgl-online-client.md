# 037 — Web build plays online against the server

**Owner:** release-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#technical-strategy, #persistence-and-save-rules, #semester-scope (Must 3)
**Depends on:** 035, 036

## Goal
The itch.io browser build signs in to https://api.fealtygames.net and uses the same
server, rules and saves as the iOS build; the offline demo stays buildable on request.

## Acceptance criteria
- [x] `ServerSession` uses `ServerClient` on every platform, including `UNITY_WEBGL`;
      `LocalServerClient` only when the scripting define `DOOMSCROLLER_OFFLINE` is set.
- [x] `tools/build-webgl.sh [--development] [--release --server-url <https url>] [--offline]`
      mirrors `build-ios.sh`: `--server-url` writes the temp `ServerSettings` through the
      same `BuildScript` path (deleted afterwards); `--release` requires an https URL
      (exit 64 otherwise); `--offline` adds `DOOMSCROLLER_OFFLINE` for that build only
      (project defines unchanged after the build) and can't be combined with
      `--server-url`. Script header documents both and the itch upload steps.
- [x] Network code works under WebGL's single thread: no `Task.Run`, `Thread`,
      `Task.Delay`/timers or `.Result`/`.Wait()` on any path from `ServerSession`,
      `ServerClient`, `UnityWebRequestTransport`, `ProfileSync` or `ServerFightService`
      (fix any found). The transport's timeout still ends a hung request on WebGL
      (UnityWebRequest `timeout`, or a frame-time check if WebGL ignores it) so
      the connection-lost screen appears.
- [x] Install id/token stay in PlayerPrefs (IndexedDB per origin on WebGL); nothing else
      persisted locally. Tests: an EditMode test asserts the session client type for the
      non-offline define set (via a factory method, not the `#if` alone).
- [x] Full `tools/run-editmode-tests.sh` passes; `tools/build-webgl.sh --release
      --server-url https://api.fealtygames.net` and `--offline` both build.
- [ ] (manual, Miles) Locally served build (`python3 -m http.server 8000` in
      `Builds/WebGL/`) against the dev server (`tools/run-server-dev.sh`): signs in, fights
      resolve on the server, a reload keeps progress.
- [ ] (manual, Miles) After deploying 036: the itch.io page signs in to the live server;
      a reload keeps progress; stopping the network shows the connection-lost screen
      and Retry recovers; the iOS TestFlight build is unaffected.

## Context
- Memory: memory/systems.md (Save and persistence, Server move, Build and test)
- May read: `Assets/Scripts/Network/`, `Assets/Scripts/Inventory/ProfileSync.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Scripts/Encounters/ServerFightService.cs`,
  `Assets/Scripts/Editor/BuildScript.cs`, `tools/build-ios.sh`, `tools/build-webgl.sh`,
  `Assets/WebGLTemplates/`, `Assets/Tests/EditMode/` (network/build tests), specs 029, 033, 036
- May write: `Assets/Scripts/Network/ServerSession.cs` (+ a small factory),
  `Assets/Scripts/Network/UnityWebRequestTransport.cs`, `Assets/Scripts/Editor/BuildScript.cs`,
  `tools/build-webgl.sh`, `Assets/Tests/EditMode/`, `CLAUDE.md` build line, `README.md`

## Out of scope
- Accounts (038–040); CORS (036); uploading to itch.io (Miles).

## Notes
- Unity batch mode: don't pair with another Unity agent.
- Until 038–040 land, each browser is its own anonymous player (as each iPhone is);
  clearing site data starts a new player.
- Question for Miles: The GDD treats iOS as the only platform and the web build was an offline demo; may I update docs/gdd/GDD.md (Technical Strategy, Semester scope Must 3) to say the browser build is a second online client on the same server for the testing phase? (answered below)
  - Answered (Miles, 2026-12-06): update gdd to make Web build an equal platform to develop to.
- WebGL transport polls per frame (Task.Yield) and aborts after timeout+2s; browser fetch timeout itself is untested (manual checks).
- Unity rewrites ProjectSettings (WebGL SENTIS define, analytics flag) on any WebGL build; revert with git checkout, not part of 037.
- Production will turn guest sign-in off once 039/040 ship; this build still uses anonymous sign-in until then.
- Approved for merge (Miles, 2026-12-06).
- Approved for merge (Miles, 2026-12-06).
