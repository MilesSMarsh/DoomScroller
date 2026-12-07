# 035 — Merge the webgl-offline branch into main

**Owner:** release-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#semester-scope (Must 3: backend and persistence; Must 1: build pipeline)
**Depends on:** none

## Goal
The browser build (tasks 028–030) lives on main next to the iOS build, so every later
web change starts from one branch.

## Acceptance criteria
- [ ] Branch `webgl-offline` (7 commits) is merged into a work branch off `main`
      (merge, not rebase; Miles merges to main). `git merge-tree` reports conflicts in
      `Assets/Scripts/Editor/BuildScript.cs`, `ProjectSettings/ProjectSettings.asset` and
      `memory/systems.md`; each is resolved keeping both sides:
      - `BuildScript.cs`: main's iOS methods and `--server-url` / temp `ServerSettings`
        handling unchanged; the branch's `BuildWebGL` / `BuildWebGLDev` added.
      - `ProjectSettings.asset`: main's iOS values (bundle id, team, icons, build number,
        URL/production settings from 021/033) win; the branch's WebGL-only values
        (template `PROJECT:DoomScrollerFit`, compression, WebGL memory) are kept.
      - `memory/systems.md`: main's text kept; the branch's offline-mode lines are kept
        as-is under Save and persistence / Build and test (the producer rewrites them
        after 037).
- [ ] Auto-merged files checked by hand: `CLAUDE.md` and `README.md` list both the iOS and
      the WebGL commands; `Assets/Scripts/Network/ServerSession.cs` still compiles against
      main's `IServerClient` (fight methods from 017); `Assets/Scripts/Feed/FeedController.cs`
      keeps main's behaviour except mouse-wheel scroll stays off (`scrollSensitivity` 0, the branch's WebGL fix).
- [ ] The branch's encounter asset edits (`Enemy_StonehornRam`, `Resource_GrassyQuarry`)
      leave `Server/data/encounters.json` current: the stale-export EditMode test passes
      (re-export via `ExportBatch` if not).
- [ ] `LocalServerClient` implements every `IServerClient` member main added after the
      branch point (fights: commit/pending/ack behave like 028's local fight path, or a
      clear "offline" failure that raises ConnectionLost — say which).
- [ ] Full `tools/run-editmode-tests.sh` passes (incl. `LocalServerClientTests`,
      `IosDevBuildAcceptanceTests`); `tools/run-server-tests.sh` passes.
- [ ] `tools/build-webgl.sh` builds `Builds/WebGL.zip` from the merged tree, and
      `tools/build-ios.sh` still exports `Builds/iOS/` (both headless, one at a time).
- [x] (manual, Miles) The WebGL zip still runs offline from
      `python3 -m http.server` and the iOS dev build still signs in to the server.

## Context
- Memory: memory/systems.md (Save and persistence, Server move, Build and test)
- May read: `git log`/`git diff main...webgl-offline`, specs `docs/tasks/done/028–034`,
  every file the branch touches, `Assets/Scripts/Network/`, `Assets/Scripts/Editor/BuildScript.cs`,
  `tools/build-ios.sh`, `tools/build-webgl.sh` (branch), `Assets/Tests/EditMode/`
- May write: the merge result on a work branch (conflicted files above, plus fixes
  needed to compile and pass tests)

## Out of scope
- Pointing the web build at the server (037), CORS (036), accounts (038–040).

## Notes
- Unity batch mode: don't pair with another Unity agent. Pair with 036 (Docker only).
- Don't delete the `webgl-offline` branch; Miles decides after merge.
- Merge is staged on branch `merge-webgl-offline`, uncommitted. `LocalServerClient` fight methods: commit returns a 400 "Offline" failure (no ConnectionLost), pending = none, ack = true. `tools/build-webgl.sh` was mode 644 on the branch; made executable.
- [x] (manual, Miles) The WebGL zip still runs offline from `python3 -m http.server`; the iOS dev build still signs in to the server
- Question for Miles: the branch set FeedController scrollSensitivity to 0 (mouse wheel stuck the feed between cards on WebGL); I restored main's 20 per the spec. Want 0 for the web build? (answered below)
  - Answered (Miles, 2026-12-06): keep 0
- Approved for merge (Miles, 2026-12-06).
