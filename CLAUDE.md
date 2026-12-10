# CLAUDE.md

Doom Scroller — a mobile RPG for iOS + web (WebGL) in Unity that plays like a social feed:
every post is an encounter; fights are simulated from the player's loadout and replayed.
Online-only, async multiplayer, no AI calls at runtime. Miles is creative director.

## Where things are

- `docs/gdd/GDD.md` — the design (what to build). Follow its Semester scope build order.
- `memory/systems.md` — each system as it is now, key files, and gaps vs. the GDD.
- `memory/content.md` — how encounter/enemy/loot data is structured and where it lives.
- `memory/ui-style.md`, `memory/narrative.md` — theme and narrative brief (Miles owns).
- `docs/tasks/` — task board (one spec per unit of work; `done/` for merged).
- `.claude/agents/` — the agent team; `.claude/rules/` — conventions and workflow.
- Load only the files your task spec names.

## Stack

Unity 6000.5.10f1, C#, UGUI single Screen Space - Overlay canvas; iOS (App Store) + web (WebGL, itch.io), both online against the same server — no Android.
Git + Git LFS for binary assets (check `.gitattributes` before adding new types).

## Build & Test Commands

- Edit Mode tests (headless): `tools/run-editmode-tests.sh [testFilter]`
  — exits 2 if the Editor has the project open; use Unity MCP then
- Server tests (headless): `tools/run-server-tests.sh`
- Server local dev (Docker Compose + Postgres): `tools/run-server-dev.sh` → http://localhost:8088/health
- Content pipeline (generate → check → critic loop → install as assets):
  `tools/content-pipeline/` — see its README; needs `memory/narrative.md` written
- Play Mode tests: none yet
- Build (iOS, on the Mac): `tools/build-ios.sh [--release --server-url https://api.fealtygames.net]` (release requires an https URL) exports Xcode project to `Builds/iOS/`;
  then `tools/build-ios-xcode.sh dev|testflight [teamId]` (env `APPLE_TEAM_ID`) — see script headers
- Browser build (WebGL, itch.io; online like iOS): `tools/build-webgl.sh [--development] [--release --server-url https://api.fealtygames.net] [--offline]` → `Builds/WebGL/` + `Builds/WebGL.zip` (`--offline` = local-profile demo); needs the WebGL module; upload steps in script header

## Reporting rule

Every agent finishes a task and reports in five lines or fewer:
1. What changed  2. Files touched  3. Test result  4. Anything left undone
5. Questions for Miles, if any.
No narrating steps, restating the task, or pasting code that's already in the files.

## Working practices

- Ask before large refactors across many files — propose the plan first.
- Don't build Should/Stretch scope early.
- When a Unity API call misbehaves, check the console via Unity MCP (CoplayDev MCP for
  Unity; needs the Editor open) instead of guessing.
