# 029 — Command-line WebGL build for itch.io

**Owner:** release-engineer
**Size:** M
**Status:** approved
**GDD:** none (Miles request: playable browser demo on itch.io; iOS build path unchanged, #semester-scope Must 1 pipeline extended)
**Depends on:** 028

## Goal
One shell command produces a browser build of Doom Scroller that Miles zips and uploads
to itch.io, so a stranger opens one link and is playing within two minutes, with no
install, account or server.

## Acceptance criteria
- [ ] `BuildScript.cs` gains `BuildWebGL` (release) and `BuildWebGLDev` (development)
      entry points that build the scenes enabled in `EditorBuildSettings` for
      `BuildTarget.WebGL` into `Builds/WebGL/` (`index.html` at its root), exit 0 only on
      success, and log `BUILD SUCCEEDED` / `BUILD FAILED` like the iOS path. iOS methods and
      their settings are unchanged.
- [ ] `tools/build-webgl.sh [--development]` runs it headless (`-buildTarget WebGL`), with
      the same `UNITY_PATH` default, Editor-open lock check (exit 2) and log error summary
      as `tools/build-ios.sh`, and prints the output folder and a ready-to-upload zip path
      (e.g. `Builds/WebGL.zip`, contents of `Builds/WebGL/` at the zip root).
- [ ] WebGL player settings, set by the build method only when they differ (then
      committed in `ProjectSettings`): portrait default canvas 540×960
      (`defaultWebScreenWidth/Height`), Gzip compression with Decompression Fallback on
      (works on itch whatever headers it sends), data caching on, no threads, release
      exception support "explicitly thrown only", product name shown in the page title.
      Any `ProjectSettings` change is listed in the report.
- [ ] The release build is a non-development build: no Debug panel, no development
      console. `--development` builds include them for Miles's own testing.
- [ ] `Builds/` stays git-ignored (already in `.gitignore`); nothing under `Builds/` is
      committed.
- [ ] The build runs with no server: it relies on 028 selecting `LocalServerClient` on
      `UNITY_WEBGL`; no `ServerSettings` asset or URL is baked in.
- [ ] `README.md` gets a short top section, above the crew description: "Play in your
      browser" with an itch.io link placeholder (`<itch link here>`), controls
      (click = tap, click-and-drag up/down = swipe the feed, drag sideways = page fight
      and village screens), that progress saves in the browser, and that it is an offline
      demo of the iOS game.
- [ ] Upload steps for Miles in `tools/build-webgl.sh`'s header or a short section in
      `tools/` docs (where the iOS steps live): itch project "Kind of project: HTML",
      upload the zip and tick "This file will be played in the browser", embed size
      540×960, enable the fullscreen button, "Mobile friendly" portrait if wanted,
      visibility Public (or Restricted with a secret link for the class).
- [ ] `CLAUDE.md` Build line names `tools/build-webgl.sh` as the offline browser demo.
- [ ] Existing EditMode suite still passes (`tools/run-editmode-tests.sh`).
- [x] (manual, Miles) Install the WebGL Build Support module for Unity 6000.5.10f1 in
      Unity Hub on the machine that runs the build (needed before anything else here).
- [x] (manual, Miles) `tools/build-webgl.sh` succeeds; the report states the zip size
      and build time.
- [x] (manual, Miles) Served locally (e.g. `python3 -m http.server` in `Builds/WebGL/`):
      the page loads to the feed, mouse click and drag work, a fight plays, and the
      "Can't reach the server" screen never shows.
- [x] (manual, Miles) On itch.io in a private/incognito window: link opens, game is at
      the feed in under two minutes on a normal connection, progress (equip an item,
      wait two seconds) survives a page reload, and no browser console errors block play.
- [x] (manual, Miles) Optional: the itch page on a phone browser accepts touch.

## Context
- Memory: memory/systems.md (Build and test)
- May read: `Assets/Scripts/Editor/BuildScript.cs`, `tools/build-ios.sh`,
  `tools/run-editmode-tests.sh`, `ProjectSettings/ProjectSettings.asset` (WebGL and
  resolution fields), `ProjectSettings/EditorBuildSettings.asset`, `.gitignore`,
  `README.md` (top section), `CLAUDE.md` (Build line), `Assets/Scripts/Network/ServerSession.cs`
- May write: `Assets/Scripts/Editor/BuildScript.cs`, `tools/build-webgl.sh`,
  `ProjectSettings/ProjectSettings.asset` (WebGL/web resolution settings only),
  `README.md` (new top section only), `CLAUDE.md` (Build line only), `.gitignore` (only
  if `Builds/WebGL.zip` isn't already covered)

## Out of scope
- Uploading to itch (Miles does it). A custom WebGL template or page art, mobile-browser
  layout fixes, analytics, a hosted server, in-browser save export.

## Notes
- The WebGL build compiles with `UNITY_WEBGL`, so 028's offline client is used
  automatically; the iOS build is untouched.
- WebGL builds are slow (IL2CPP to wasm); give the batch run a long timeout. Only one
  Unity process per project: don't run while the Editor or tests are open.
- Check current itch.io Unity WebGL guidance before settling compression; Gzip +
  Decompression Fallback is the safe default, Brotli needs server headers itch may not send.
- Saves live in the browser's IndexedDB for the itch page; a re-upload may give the page a
  new storage path and start players fresh. Acceptable for the demo; note it in the
  report if seen.
- Miles decided: `webgl-offline` stays a separate branch for now (not merged into `main`).
- Miles decided: the itch build is a release build (no Debug panel).
- Approved for merge (Miles, 2026-12-02).
