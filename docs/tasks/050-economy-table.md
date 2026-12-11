# 050 — Economy table v1 (prices, drop rates, potions, region pacing)

**Owner:** economy-balance-analyst
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#semester-scope (Must 2), #progression, #feed-generation (resets and return trips), #combat (rewards scale with max HP)
**Depends on:** none

## Goal
One economy table that sets prices, drop rates, potion values and pacing targets for two
regions (Green Valley, Forest), so region content, boss rewards and the balance pass have
numbers to aim at instead of placeholders.

## Acceptance criteria
- [x] `docs/balance/economy-table.md` exists with, for each of the two regions: target
      gold/min, XP/min and materials/min for a typical player at 100% max HP; target time
      to clear the region (entry loadout → beats the solo boss above 50% max HP); level
      and gear rarity expected at region entry and exit (the "reference loadouts" the
      combat analyst and the 064 sim tool will use, written as weapon/equipment
      definition ids + rarity + level + attributes).
- [x] Drop rates: `percentByRarity` bands and item counts per card role (normal fight,
      stretch fight, Ambush, Treasure, Dungeon final reward, solo boss) per region; gold
      per card role per region; resource-node material yields per region, with Forest
      strictly more efficient per minute than Green Valley (GDD resets and return trips).
- [x] Potions: Restoration as a % of true max HP (GDD), Revive and Restoration gold
      values; Alchemist upgrade costs and Tavern refill surcharge.
- [x] Prices: Market, Wandering Merchant and Blacksmith (craft, Empower, Reroll) costs,
      with one sentence on each shop's distinct role.
- [x] No-farming-streak multipliers for back-to-back no-risk cards (used by 054) and a
      solo-boss reward package per region (gold, XP, loot band; the key item is not
      priced and never sold).
- [x] Every row names the asset/field or code constant it maps to, its current value and
      the proposed value (e.g. `RewardGenerator.RarityPower`, `ComputeGoldReward`,
      `Potion_Restoration.potionAmount`, `tools/content-pipeline/bands.json`).
- [x] Any arithmetic over many values is done by a script the analyst runs (kept under
      `docs/balance/tools/`), not in reasoning; its summary is quoted in the table.

## Context
- Memory: memory/content.md, memory/systems.md (Loot and items; Village and shops; Health, loss and regen; Crafting)
- May read: `Assets/Resources/` (encounters, weapon/equipment definitions, materials,
  recipes, `Items/`, `WeaponUpgradeConfig.asset`), `Assets/Scripts/Progression/RewardGenerator.cs`,
  `MarketGenerator.cs`, `WanderingMerchantGenerator.cs`, `WeaponUpgrader.cs`,
  `Assets/Scripts/Encounters/VillageAlchemistView.cs`, `VillageTavernView.cs` (costs only),
  `docs/content/regions/Region_GreenValley.json`, `tools/content-pipeline/bands.json`,
  `memory/narrative.md` (World table only)
- May write: `docs/balance/economy-table.md`, `docs/balance/tools/`

## Out of scope
- Editing any asset or code (067/068 apply approved numbers). IAP prices, arena reward
  thresholds, daily mission rewards, Should regions (Desert onward).

## Notes
- Parallel: read-only, no Unity. Can run alongside any one Unity agent (e.g. 051).
- Session pacing (20–30 min before running low on max HP) is a shared target with the
  combat analyst (066); state the card-time assumption (seconds per card type) you use.
- Max-HP reward scaling is decided by the GDD (linear, 20% floor = a fifth); don't
  re-decide it, just price around it.
- Resolved (Miles): halve enemy XP; exit levels now 13 (GV) and 28 (Forest).
  - Answered (Miles, 2026-12-10): halve xp
- Resolved (Miles): the 50%-HP key rule is dropped; boss respawns and is farmable.
  - Answered (Miles, 2026-12-10): yes update gdd to the new mechanic
- Resolved (Miles): Dungeon_BonewroughtDepths 10000 gold is a typo; all rewards to be rebalanced (3b lists every encounter).
  - Answered (Miles, 2026-12-10): yes we will need to balance all the rewards
- Approved for merge (Miles, 2026-12-10).
