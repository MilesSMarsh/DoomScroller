# 058 — Boss, key-item and Region Gate assets for both regions

**Owner:** content-designer
**Size:** S
**Status:** done
**GDD:** docs/gdd/GDD.md#boss-types (Solo boss), #feed-generation (Regions)
**Depends on:** 050, 052, 057

## Goal
Each region has its solo boss, its key item (a strong crafting material) and its Region
Gate as data: Ulmar the Storm Roc (Green Valley, may drop the Roc Pinion; its gate leads
to the Forest) and the Forest's stone-golem boss (may drop the Golem Core; its gate leads
to the Desert, which isn't built yet).

## Acceptance criteria
- [ ] `Encounters/Boss_UlmarStormRoc.asset` from `docs/content/regions/Region_GreenValley.json`
      `soloBoss` (stats, weaknesses, lines, XP, gold, regen as a placeholder) with a large
      loot package (item count and rarity band from `docs/balance/economy-table.md` boss
      rows), `keyItem` Roc Pinion, `keyItemDropChance` and `keyItemRarity` from the
      economy table (35% GV), all flagged placeholder. `Region_GreenValley.boss` set.
- [ ] Forest boss per `memory/narrative.md` (a stone golem with trees growing from its
      back): name, epithet, one-sentence description, intro/victory/defeat lines, stats
      above the Forest range, weaknesses, loot package from existing Forest-themed
      weapons/equipment/materials per the economy table, `keyItem` Golem Core (30%).
      `Region_Forest.boss` set.
- [ ] Key items as materials in `Resources/MaterialDefinitions/`: `RocPinion` and
      `GolemCore`, `bossDrop` = true (never sold or stocked).
- [ ] Region Gates (`EncounterType.RegionGate`): `RegionGate_ToForest` (`targetRegionId`
      `forest`) set as `Region_GreenValley.gate`; `RegionGate_ToDesert` (`targetRegionId`
      `desert`, `targetRegionName` "Desert") set as `Region_Forest.gate`. Title,
      one-sentence description in the narrative tone; the Desert gate's text reads well
      while the road is closed.
- [ ] Encounter and region data re-exported (`Server/data/encounters.json`,
      `regions.json`); stale-data, 057's boss-above-range and gate checks pass.
- [ ] `tools/run-editmode-tests.sh` passes (update `ResourcesNamingTests` only if the new
      `Boss_`/`RegionGate_` prefixes break it, and say so).

## Context
- Memory: memory/narrative.md, memory/content.md
- May read: `docs/content/regions/Region_GreenValley.json`, `docs/balance/economy-table.md`
  (boss and key-item rows), `Assets/Resources/Encounters/`, `Assets/Resources/Regions/`,
  `Assets/Resources/WeaponDefinitions/`, `EquipmentDefinitions/`, `MaterialDefinitions/`
- May write: `Assets/Resources/Encounters/Boss_*`, `Assets/Resources/Encounters/RegionGate_*`,
  `Assets/Resources/Regions/`, `Assets/Resources/MaterialDefinitions/RocPinion.asset`,
  `GolemCore.asset`, `Server/data/`

## Out of scope
- Recipes using the key items (063), boss numbers beyond placeholders (066/067), new
  weapons or materials other than the two key items, boss art, a Desert region asset.

## Notes
- Parallel: pair with 059 (backend) or an analyst.
- Region progression follows the GDD/narrative World table (Green Valley → Forest →
  Desert) regardless of what's built this semester.
- Question for Miles: the Golem Core opens the Desert, which isn't in this semester's two regions. Grant it now as a milestone item ("the road to the Desert isn't open yet"), or hold the Forest boss's key item until the Desert exists? (resolved: the Golem Core is a crafting drop; the Forest's gate leads to the Desert and says it isn't open yet)
  - Answered (Miles, 2026-12-10): ignore the timeline but follow region progression in the gdd
- Placeholders: Forest boss "Torvun the Rootback Golem" (700 HP, 28 dmg, 0.7 speed), both key items at Relic rarity, regen 10%/h, key-item gold value 0; artwork unset.
- [x] (manual, Miles) Check the boss and gate card text and the Forest boss name in the Editor.
- Approved for merge (Miles, 2026-12-11).
