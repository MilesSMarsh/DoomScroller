# 017 — Feed fights commit through the server

**Owner:** gameplay-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#combat, #where-combat-runs, #persistence-and-save-rules
**Depends on:** 009, 014, 016

## Goal
Tapping into a feed fight asks the server for the result and replays it; quitting
mid-replay and reopening replays the same fight.

## Acceptance criteria
- [x] `CombatResolutionView` (Enemy and Ambush cards) calls `CommitFight` on tap-in and
      plays the returned `FightResult` through 009's playback. No device-side seed for
      these fights. The armed-Revive flag sent is `AutoConsumeRevivePotions` (no card
      toggle yet; Miles, Q5).
- [x] The local profile applies the server's HP loss and Revive use (reloading the
      returned profile state or applying the same rule) and takes the new revision
      before the next save; rewards still roll on the device and save via `SaveProfile`
      (client keeps the economy; Miles, Q6).
- [x] On launch, `GetPendingFight` runs after the profile loads; a pending fight opens
      its replay before the feed is usable, then is acknowledged.
- [x] Network failure on tap-in shows 014's screen; Retry resends the same fight id.
- [x] Badge (`WinOddsEstimator`) stays on the device and unchanged.
- [x] EditMode tests with a fake client: tap-in sends one commit with a stable fight id
      across retries; a pending fight at launch is replayed then acknowledged; a server
      loss result applies the HP loss exactly once.
- [x] (manual, Miles) Lose a fight, force-quit during the replay, reopen: the same fight
      replays and HP dropped once. Win a fight with a Revive carried: Revive kept.

## Context
- Memory: memory/systems.md (Combat; Feed; Save and persistence)
- May read: `Encounters/CombatResolutionView.cs`, `Combat/CombatPlaybackView.cs`,
  `Inventory/ProfileController.cs`, `Assets/Scripts/Network/IServerClient.cs`,
  `Encounters/EncounterFlowController.cs`
- May write: those files except `IServerClient.cs`, new
  `Assets/Tests/EditMode/ServerFightFlowTests.cs`

## Out of scope
- Dungeon and resource-node fights (still device-resolved; gap), 2x/skip, armed-Revive
  card toggle, hold-to-commit.

## Notes
- Pending-fight replay approximates start HP (loss: current + 25% penalty) and Revive bar (assumes 50%) since the loaded profile is post-fight. Pending-at-launch flow itself (view/coroutines) has no EditMode coverage; the service pieces do.
- Also touched `Inventory/ProfileSync.cs` (added `SetRevision`), outside the listed write set.
- [x] (manual, Miles) Lose a fight, force-quit during the replay, reopen: same fight replays, HP dropped once. Win with a Revive carried: Revive kept.
- Manual check FAILED (Miles, 2026-11-19): "Lose a fight, force-quit during the replay, reopen: same fight replays, HP dropp…" — couldnt start the fight card shown and fight didnt play
- Fix for failed manual check: server answers 400 for Ambush cards (its `IsFight` is Enemy-only) and for encounters missing from `Server/data/encounters.json` (19 of 40 assets). The view now falls back to a device-resolved fight on a 400 instead of stopping at "Couldn't start the fight".
- Question for Miles: should the server resolve Ambush and carry the full encounter catalog (backend task)? Until then those cards fall back to device-side seeds. (answered below)
  - Answered (Miles, 2026-11-19): yes
- Approved for merge (Miles, 2026-11-19).
