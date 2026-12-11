# 051 — Region data model, region-aware feed draw, travel

**Owner:** gameplay-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#feed-generation (Regions, Card mix, Resets and return trips), #semester-scope (Must 5)
**Depends on:** none

## Goal
The feed draws only from the region the player is in, using that region's card mix, and
the player can travel between unlocked regions; travel feels like teleporting, with the
old region's cards gone. Green Valley is unlocked for everyone.

## Acceptance criteria
- [x] `Feed/RegionDefinition.cs` ScriptableObject (Create menu `DoomScroller/Region`),
      loaded by folder from `Resources/Regions/` (path a `const`): `regionId`,
      `displayName`, `tagline`, `order`, difficulty ranges (min/max `enemyHealth`,
      `enemyAttackDamage`, `baseXpReward`), `cards` (`EncounterData[]`), per-`EncounterType`
      draw weights. No key-item or unlock-requirement field: a region opens only through
      its Region Gate (057/059/060). Leave room for 057's boss and gate fields; don't add
      them here.
- [x] Plain C# `Feed/RegionFeedDrawer` (injected `System.Random`): picks a type by the
      region's weights, then a card of that type from the region's cards via a per-type
      shuffle bag; types with no drawable card are skipped; `FeedDrawRules` (no Ambush at
      the floor) still applies. `FeedController.DrawNext` uses it. Encounters in no
      region are never drawn (one warning listing them). Landing stays first-open only.
- [x] `SaveData` gains `currentRegionId` and `unlockedRegionIds`. Old saves (fields
      missing) load as current = unlocked = the `order` 1 region. A saved current region
      that isn't unlocked or no longer exists falls back to the order-1 region.
- [x] Plain C# `Progression/RegionProgress` (on `ProfileController`): `Current`,
      `Unlocked`, `IsUnlocked(id)`, `TravelTo(id)` (refuses locked ids), `Unlock(id)`,
      `Changed` event. Travel is a teleport: every card in the feed (ahead, visible and
      the swipe-back cards behind) is cleared and the feed is redrawn fresh from the new
      region; no old-region card stays reachable.
- [x] `RegionDefinition` validation helper (used by tests and content): every enemy-type
      card's HP, damage and XP sit inside its region's ranges; reports offenders.
- [x] Debug panel: "Unlock all regions" and "Travel: next region" buttons (local only;
      060 replaces the unlock button with server-backed gate/boss debug buttons).
- [x] EditMode tests: type weights respected over 10k seeded draws (±2%); only the
      region's cards drawn; no Ambush at floor; travel refuses locked; old-save default;
      travel leaves no old-region card anywhere in the feed (ahead or behind);
      out-of-range validation. Full `tools/run-editmode-tests.sh` passes.
- [x] Without any region asset the feed still works (all non-Landing cards, uniform
      weights, one warning), so this merges before 052.

## Context
- Memory: memory/systems.md (Feed; Save and persistence; Debug tools), memory/content.md
- May read: `Assets/Scripts/Feed/`, `Assets/Scripts/Progression/SaveData.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Scripts/UI/DebugPanelController.cs`,
  `docs/content/regions/Region_GreenValley.json` (shape only), `.claude/rules/unity-conventions.md`,
  feed tests in `Assets/Tests/EditMode/`
- May write: `Assets/Scripts/Feed/`, `Assets/Scripts/Progression/` (RegionProgress,
  SaveData fields), `ProfileController.cs` (wire-up only), `DebugPanelController.cs`,
  `Assets/Tests/EditMode/`

## Out of scope
- Region assets (052), region UI (053), swipe pressure and streaks (054), Ambush grace
  (071), bosses and Region Gates (057+), server-owned unlocks (059), first-session cards,
  travel animation.

## Notes
- Parallel: pair with 050 (analyst) or 055/072 (backend, no Unity).
- Card difficulty comes from the card's authored stats within its region's range; the
  feed never scales cards by player gear (GDD).
- Save shape change is additive; old saves must keep loading.
- Region ids used across specs: `green_valley`, `forest`, `desert` (Desert has no asset
  this semester).
- Question for Miles: on travel, should the two swipe-back cards stay from the old region (proposed) or be cleared? (resolved)
  - Answered (Miles, 2026-12-10): be cleared, travel should feel like teleporting to a new zone not gradually.
- [x] (manual, Miles) In the Editor: Debug panel > Unlock all regions, Travel: next region; all cards reset to a fresh feed with no old swipe-back cards (the scene-level clear in `FeedController.RebuildForRegion` has no EditMode test; tests cover the drawer and RegionProgress). Needs a Region asset (052) to see a change.
- Approved for merge (Miles, 2026-12-10).
