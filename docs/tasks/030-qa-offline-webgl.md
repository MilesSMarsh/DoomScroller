# 030 — QA: offline client and iOS path unchanged

**Owner:** qa-tester
**Size:** S
**Status:** approved
**GDD:** none (Miles request: offline WebGL demo for itch.io)
**Depends on:** 028, 029

## Goal
Confirm the offline browser build can't hit the connection-lost screen or lose a save
through the local client, and that the iOS (server) path is untouched.

## Acceptance criteria
- [ ] EditMode suite passes (`tools/run-editmode-tests.sh`), including 028's
      `LocalServerClientTests` and the existing server/profile tests.
- [ ] Missing cases from this list are added to `Assets/Tests/EditMode/LocalServerClientTests.cs`
      (in-memory store, fixed clock, no network): a debounced save burst through
      `ProfileSync` (several `RequestSave` + `Pump`, then `Flush`) ends with the last JSON
      stored and no `ConnectionLost`; a save after a 400 fight fallback still succeeds; a
      fresh `LocalServerClient` over the same store (page reload) loads the last saved
      JSON as `IsNew = false`; a storage write that throws still returns Ok.
- [ ] Without `UNITY_WEBGL` / `DOOMSCROLLER_OFFLINE`, `ServerSession` still creates
      `ServerClient` (check by reading `ServerSession.cs`; report the line).
- [ ] Failures reported per test with file and line, sent back to the owning agent.

## Context
- Memory: memory/systems.md (Save and persistence)
- May read: `Assets/Scripts/Network/`, `Assets/Scripts/Inventory/ProfileSync.cs`,
  `Assets/Scripts/Encounters/ServerFightService.cs`,
  `Assets/Tests/EditMode/LocalServerClientTests.cs`, `ProfileSyncTests.cs`
- May write: `Assets/Tests/EditMode/LocalServerClientTests.cs`

## Out of scope
- Building or playing the WebGL build (029's manual checks, Miles). Server tests (no
  server change).

## Notes
- Approved for merge (Miles, 2026-12-02).
