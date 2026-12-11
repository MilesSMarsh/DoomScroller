# 057 — Boss and Region Gate data, boss crafting drops, enemy start HP, export

**Owner:** gameplay-engineer
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#boss-types (Solo boss), #encounter-types, #feed-generation (Regions)
**Depends on:** 051

## Goal
A solo boss and its region's Region Gate can be authored as data: the boss drops a big
loot package plus a chance at its key item (a strong crafting material), the shared
combat library supports persistent boss HP, and the server receives the boss, gate and
region data it needs.

## Acceptance criteria
- [x] `EncounterType.Boss` then `EncounterType.RegionGate` appended (ordinal order kept).
      Boss fields on `EncounterData` (shown only for Boss in the inspector/creator
      window): `bossHpRegenPercentPerHour`, `epithet`, `introLine`, `victoryLine`,
      `defeatLine`, `keyItem` (`MaterialDefinition`), `keyItemDropChance` (0–1),
      `keyItemRarity` (`ItemRarity`). The normal `lootTable` holds the boss's loot
      package. Gate fields (shown only for RegionGate): `targetRegionId`,
      `targetRegionName` (display name used when no region asset has that id yet).
- [x] The key item is a normal crafting material: `MaterialDefinition.bossDrop` (bool,
      default false). A `bossDrop` material is never stocked by the Market or Wandering
      Merchant and never picked by generic/random material rolls or resource nodes;
      it reaches the player only from a boss win and can't be sold (economy table: keys
      are not priced and never sold). It saves, stacks and is used by recipes like any
      material. No `KeyItem` item category.
- [x] `RegionDefinition` gains `boss` and `gate` (`EncounterData`), `bossChancePerCard`
      (placeholder), `bossGuaranteeAfterCards` (20), and `gateGuaranteeAfterCards`
      (placeholder 20). The boss and gate are not in `cards`, and the type-weight shuffle
      never draws Boss or RegionGate (060 places them).
- [x] Validation: a gate's `targetRegionId` isn't its own region; a target with no region
      asset is allowed (closed gate, reported as info); bosses are excluded from 051's
      Enemy-type range counts and a separate check reports a boss whose HP or damage is
      not above its region's range (GDD: outside the power band).
- [x] CombatCore `FightInput` gains an optional enemy start HP (default = enemy max, so
      every existing fight and fixture is unchanged); `FightResult` reports the enemy's
      final HP. JSON round-trip kept; server still compiles.
- [x] `FightInputBuilder` and `WinOddsEstimator` take an optional enemy start HP.
- [x] `EncounterDataExporter` writes Boss entries to `Server/data/encounters.json` (with
      regen) and writes `Server/data/regions.json` (id, order, card ids, boss id, gate id,
      gate target region id). The stale-data EditMode test covers both files.
- [x] EditMode tests: enum ordinals; start-HP fights deterministic and unchanged at
      default; exporter output; `bossDrop` materials never appear in Market, Merchant or
      generic material rolls over seeded runs and can't be sold; gate validation. Full
      `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/systems.md (Combat; Encounters and dungeons; Feed; Crafting), memory/content.md
- May read: `Assets/Scripts/Feed/EncounterData.cs`, `EncounterType.cs`, `RegionDefinition.cs`,
  `Assets/Scripts/CombatCore/`, `Assets/Scripts/Combat/FightInputBuilder.cs`,
  `WinOddsEstimator.cs`, `Assets/Scripts/Inventory/MaterialDefinition.cs`,
  `Assets/Scripts/Progression/MarketGenerator.cs`, `WanderingMerchantGenerator.cs`,
  `MaterialGenerator.cs`, `RewardGenerator.cs`, `Assets/Scripts/Editor/EncounterDataExporter.cs`,
  `Assets/Editor/EncounterCreatorWindow.cs`, `Server/data/`, `Server/src/DoomScroller.Server/Encounters.cs` (read only)
- May write: those Unity files (generators: `bossDrop` exclusion only), `Server/data/encounters.json`,
  `Server/data/regions.json`, `Assets/Tests/EditMode/`

## Out of scope
- Boss, key-item and gate assets (058), recipes using key items (063), server boss fights
  and gate unlocks (059), boss/gate placement, loot roll and flow (060), UI (061).

## Notes
- Parallel: pair with 055/072 (backend) or an analyst.
- Changing `FightInput`/`FightResult` touches the server's compiled CombatCore; run
  `tools/run-server-tests.sh` too and report it.
- Crafting matches ingredient rarity to the recipe's output rarity, so a key item drops
  at a fixed `keyItemRarity` and its recipes (063) are authored at that rarity; no
  crafting-code change.
- Question for Miles: the GDD (Feed generation → Regions, Boss types → Solo boss, Encounter types table) and `memory/narrative.md` (World table: "Each solo boss drops the key item that opens the next region") still describe the key item as the unlock. Should the producer update the GDD to the Region Gate design, and will you update the narrative line? (resolved: producer updates the GDD; the narrative line is Miles's)
  - Answered (Miles, 2026-12-10): yes
- Enemy start HP lives on `EnemySideInput.startHp` (0 = full, clamped to max); `FightResult.finalEnemyHp` already existed. Server tests: 78 passed.
- Not done: Encounter Creator window has no Boss/Gate tabs (inspector hides the other-type fields via `EncounterDataEditor`); 058 must put `bossDrop` materials in `Resources/MaterialDefinitions` so saves restore them.
- [x] (manual, Miles) Open a Boss and a RegionGate EncounterData in the Inspector and confirm only that type's fields show.
- Approved for merge (Miles, 2026-12-11).
