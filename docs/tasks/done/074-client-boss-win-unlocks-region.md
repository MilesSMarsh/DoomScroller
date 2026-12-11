# 074 — Client: a boss win unlocks the next region; the gate card only travels

**Owner:** gameplay-engineer
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#feed-generation (Regions), #encounter-types (Region Gate)
**Depends on:** 060, 073

## Goal
Right after the first win against a region's boss the next region is unlocked (reachable
from the Crossroads), and the Region Gate card in the feed is a quick-travel card to it.

## Acceptance criteria
- [x] Online: `ServerFightService` applies the boss response's `unlockedRegionIds` (073)
      via `RegionProgress.ApplyServerRegions(current region unchanged, list)`, also for a
      recovered pending fight. The player stays in the current region.
- [x] Offline (`BossProgress.RecordLocal` path and Debug "Defeat boss (open gate)"): a win
      also unlocks the gate's target region if it has a region asset, same rule as 073.
      Old offline saves with an open gate get the target unlocked on load.
- [x] `RegionGateService`: Enter travels with `RegionProgress.TravelTo(target)` when the
      target is unlocked (no unlock, no `POST /regions/gate` call); not unlocked →
      `NotOpen`; target with no region asset → `Closed` as today.
- [x] `BossGatePlacer`: the gate is the next card after the first win (as today) and is
      then never redrawn (Miles, 2026-12-11); a closed gate also shows once only.
- [x] EditMode tests (extend `BossFlowTests`): online response unlocks without travel;
      offline win unlocks; Forest-boss win unlocks nothing; gate Enter travels only when
      unlocked; gate shown once after unlock; closed gate once; old save backfill. Full
      `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Editor, offline and against `tools/run-server-dev.sh`: Debug "Defeat
      boss (open gate)" in Green Valley, player stays in Green Valley, the gate card is
      next, Enter lands in the Forest with only Forest cards; Debug panel shows Forest
      unlocked before entering.

## Context
- Memory: memory/systems.md (Feed; Combat; Save and persistence)
- May read: `Assets/Scripts/Progression/BossProgress.cs`, `RegionProgress.cs`,
  `Assets/Scripts/Encounters/RegionGateService.cs`, `ServerFightService.cs`,
  `CombatResolutionView.cs` (boss record only), `Assets/Scripts/Feed/BossGatePlacer.cs`,
  `Assets/Scripts/Network/IServerClient.cs`, `ServerClient.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Scripts/UI/DebugPanelController.cs`,
  `Assets/Tests/EditMode/BossFlowTests.cs`
- May write: those files (logic only), `Assets/Tests/EditMode/`

## Out of scope
- Server (073), Crossroads UI (053), boss/gate text and reward messages (061).

## Notes
- Deploy together with 073 (see its Notes).
- Online unlocks need 073's `unlockedRegionIds` field on the fight response (read in `ServerClient`).
- Parallel: pair with 073 (backend) or an analyst; not with 053 or another Unity agent.
- Question for Miles: after the first win, should the gate card keep recurring in the boss's region as a shortcut (spec default), or show only once since the Crossroads also travels there?
  - Answered (Miles, 2026-12-11): only once — the gate card shows once after the first win and is not redrawn; the Crossroads handles later travel.
- Approved for merge (Miles, 2026-12-11).
