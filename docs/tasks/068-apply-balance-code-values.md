# 068 — Apply approved balance numbers that live in code, as data; boss cooldown

**Owner:** gameplay-engineer
**Size:** M
**Status:** todo
**GDD:** docs/gdd/GDD.md#progression (economy table), #combat, #boss-types
**Depends on:** 065 (done), 066 (approved by Miles)

## Goal
Numbers the analysts set that are still code constants become data the content-designer
and analysts can change, holding the approved values; a beaten boss stays away for 30
cards.

## Acceptance criteria
- [ ] Boss cooldown (065 R7 as changed by Miles): `RegionDefinition.bossCooldownAfterWinCards`
      (default 30). After a win against a region's boss, `BossGatePlacer` doesn't draw that
      boss for the next 30 cards drawn in that region; then the normal
      `bossChancePerCard` / `bossGuaranteeAfterCards` apply, with the guarantee counted from
      the end of the cooldown. The counter is saved in `SaveData`; old saves load with no
      cooldown running.
- [ ] Economy-table "code" rows (`docs/balance/economy-table.md`) move into a data asset
      (`FeedTuning` or a new single `EconomyConfig` in `Resources/`) holding the approved
      value; code reads it: `RewardGenerator.RarityGoldValue` (12/30/55/100/180),
      `RarityPower` (keep), Alchemist costs (20/15 gold, 2/1 mats), `VillageTavernView`
      refill (10/5), `MarketGenerator.TierPrices` (30/75/160) and `MaterialPrice` (25),
      `WanderingMerchantGenerator.PriceMarkup` (3.0).
- [ ] Restoration potions restore a % of true max HP (`potionAmount` read as percent);
      old saves keep their potions.
- [ ] 066 "code" rows (`docs/balance/region-combat.md`, PLACEHOLDER until 066 is
      approved, e.g. `WinOddsEstimator` tier boundaries): fill this list from 066 before
      starting.
- [ ] Not applied: 065 R8 (no-risk payout multiplier) — dropped by Miles; the streak only
      lowers Treasure/Resource draw weight and rewards never shrink.
- [ ] Any number the server also uses (e.g. Revive, penalty) stays in sync; say so if the
      server needs a 055-style follow-up. The boss cooldown is client-side card placement
      only (the server never places cards).
- [ ] EditMode tests (at most 5): boss not drawn during the cooldown and due after it;
      cooldown survives save/load; old save without the field has no cooldown; Restoration
      % heal; moved values default to the approved numbers. Full
      `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/systems.md (Feed; Loot and items; Village and shops; Health, loss and regen)
- May read: `docs/balance/`, `Assets/Scripts/Feed/BossGatePlacer.cs`,
  `Assets/Scripts/Feed/RegionDefinition.cs`, `Assets/Scripts/Progression/BossProgress.cs`,
  the save-data class, the code files each economy row names, related tests
  (`BossFlowTests` and each system's existing test file)
- May write: those code files, `Assets/Resources/EconomyConfig.asset`, `FeedTuning.asset`,
  `Assets/Resources/Regions/` (only the new cooldown field), `Assets/Tests/EditMode/`

## Out of scope
- Data rows (067), server code, the key-item Empower cost (067, data in
  `WeaponUpgradeConfig`), any no-risk payout multiplier.

## Notes
- Parallel: pair with an analyst or the backend; run before 067, not at the same time.
