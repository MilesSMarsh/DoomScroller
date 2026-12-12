# 068 — Apply approved balance numbers that live in code, as data; boss cooldown

**Owner:** gameplay-engineer
**Size:** L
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
- [ ] Gear tiers by region (GDD #progression, Miles 2026-12-11; GV Plain→Tempered, Forest
      Tempered→Runed, Runed needs a Roc Pinion, Relic a Golem Core, no Exalted):
      - Key items count at any rarity: for `MaterialDefinition.bossDrop` materials,
        `PlayerLoadout.HasIngredients` / `ConsumeNamedIngredients` / recipe discovery in
        `IsRecipeUnlocked` ignore the rarity match (today a Runed recipe would need a Runed
        Roc Pinion, and Empower checks the weapon's current rarity, so a Tempered→Runed
        Empower would need a Tempered one). Other materials keep the exact-rarity rule.
      - `WeaponUpgradeConfig.maxEmpowerRarity` (default Exalted; set to Relic in the asset):
        `WeaponUpgrader.CanEmpower` is false at or above it; the Blacksmith shows the
        Empower button disabled. Empower cost stays per tier only (each tier belongs to one
        region, so no region-indexed cost is needed); 067 sets the ingredients.
      - Shops follow the current region's band (region `order` 1 = GV, 2 = Forest; read the
        current region from `RegionProgress`): `MarketGenerator` gear rolls the region's two
        tiers (GV Plain/Tempered, Forest Tempered/Runed; `TierPrices` stays per rarity);
        `WanderingMerchantGenerator` rolls the region's upper tier with the rare tier (GV
        Runed, Forest Relic) at 5% of stock and never Exalted. Bands live in the new
        `EconomyConfig` per region order, so later regions add a row, not code.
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
- [ ] EditMode tests (at most 5): boss not drawn during the cooldown and due after it,
      surviving save/load (old save: no cooldown); a Runed recipe and a Tempered→Runed
      Empower accept a Roc Pinion of any rarity; Empower blocked at `maxEmpowerRarity`;
      Market/Merchant stock stays in the region's band; Restoration % heal. Full
      `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/systems.md (Feed; Loot and items; Village and shops; Blacksmith; Health, loss and regen)
- May read: `docs/balance/`, `Assets/Scripts/Feed/BossGatePlacer.cs`,
  `Assets/Scripts/Feed/RegionDefinition.cs`, `Assets/Scripts/Progression/BossProgress.cs`,
  `Assets/Scripts/Progression/RegionProgress.cs`, `Inventory/PlayerLoadout.cs`,
  `Inventory/WeaponUpgradeConfig.cs`, `Progression/WeaponUpgrader.cs`,
  `Encounters/VillageBlacksmithView.cs`, `Progression/MarketGenerator.cs`,
  `Progression/WanderingMerchantGenerator.cs`,
  the save-data class, the code files each economy row names, related tests
  (`BossFlowTests` and each system's existing test file)
- May write: those code files, `Assets/Resources/EconomyConfig.asset`, `FeedTuning.asset`,
  `WeaponUpgradeConfig.asset` (`maxEmpowerRarity` only),
  `Assets/Resources/Regions/` (only the new cooldown field), `Assets/Tests/EditMode/`

## Out of scope
- Data rows (067: loot bands, recipe key items, Empower ingredients), server code, any
  no-risk payout multiplier.

## Notes
- Parallel: pair with an analyst or the backend; run before 067, not at the same time.
- Question for Miles: shops are written to follow the region's gear band (Market GV Plain/Tempered, Forest Tempered/Runed; Wandering Merchant rare tier at 5%, never Exalted), since today a third of Market gear is Runed and the Merchant sells Exalted; OK? (answered below)
  - Answered (Miles, 2026-12-11): ok
