# 073 — Server: a boss win unlocks the next region; the gate only travels

**Owner:** backend-engineer
**Size:** S
**Status:** done
**GDD:** docs/gdd/GDD.md#feed-generation (Regions), #boss-types (Solo boss)
**Depends on:** 059

## Goal
The first win against a region's boss unlocks the next region on the server right away;
the Region Gate is just a quick way to travel there and never unlocks anything.

## Acceptance criteria
- [ ] In the `POST /fights` boss-win transaction (`RegionState.RecordFight`), a win opens
      the region's gate (as today) and adds the gate's target region to
      `unlockedRegionIds` if that region exists in `regions.json`. The current region does
      not change. Idempotent: later wins change nothing. A target with no region (Forest →
      Desert) unlocks nothing; the gate still records as opened (client shows it closed).
- [ ] Boss fight response (and the stored fight extra, so pending-fight recovery matches)
      adds `regionUnlocked` (the newly unlocked region id, or empty) and
      `unlockedRegionIds` (the full list after the fight).
- [ ] `/debug/defeat-boss` unlocks the same way (it goes through `RecordFight`).
- [ ] `POST /regions/gate` is travel-only: gate open and target already unlocked → set
      `currentRegionId` and answer as today; otherwise 400 ("Gate is not open yet." /
      "Gate target region is not open yet."). It never adds to `unlockedRegionIds`.
- [ ] Existing profiles: `RegionState.Normalize` backfills an unlock for every open gate
      whose target region exists (players who beat the boss but never entered the gate
      get the next region).
- [ ] Server tests (extend `BossTests.cs`): first win unlocks Forest and leaves current
      region; second win no change; Forest-boss win unlocks nothing (no Desert region);
      response fields; gate entry before unlock refused, after unlock moves the player;
      backfill of an open gate; `PUT /profile` adding an unlock still ignored.
      `tools/run-server-tests.sh` passes.

## Context
- Memory: memory/systems.md (Server)
- May read: `Server/src/DoomScroller.Server/Bosses.cs`, `Fights.cs`, `Profile.cs`,
  `Program.cs`, `Server/data/regions.json`, `Server/tests/DoomScroller.Server.Tests/BossTests.cs`
- May write: `Bosses.cs`, `Fights.cs`, `Program.cs` (response shape only),
  `Server/tests/DoomScroller.Server.Tests/BossTests.cs`

## Out of scope
- Client handling (074), deploying.

## Notes
- Deploy together with 074. A new client on the old server never unlocks the Forest (its
  gate only travels); an old client on the new server hides the gate once its target is
  unlocked. Miles ships server and client in the same release.
- `Profile.cs` has an uncommitted change from 072; coordinate (072 first, or same diff).
- Parallel: pair with 053 or 074 (Unity agents); not with 072.
- Approved for merge (Miles, 2026-12-11).
