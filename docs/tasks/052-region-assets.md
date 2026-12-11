# 052 — Region assets: Green Valley and Forest

**Owner:** content-designer
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#feed-generation (Regions, Card mix)
**Depends on:** 051

## Goal
Two playable regions exist as data: Green Valley (from the approved content-pipeline
region) and a Forest shell built from existing cards that fit it, so the feed changes
when the player travels.

## Acceptance criteria
- [ ] `Assets/Resources/Regions/Region_GreenValley.asset` (`regionId` `green_valley`):
      name, tagline, difficulty ranges from `docs/content/regions/Region_GreenValley.json`,
      `order` 1; cards = the JSON's `existingCards` plus the Green Valley-themed cards
      added since (Enemy_GriskGoblin, Enemy_DewdropSlime, Enemy_BurrowBadger,
      Enemy_StonehornRam, Ambush_GoblinRaidingParty, Resource_GrassyQuarry,
      Resource_WildHerbPatch) if they sit inside its range and fit the narrative brief.
- [ ] `Region_Forest.asset` (`regionId` `forest`): `order` 2 (opened by Green Valley's
      Region Gate, 058/060; no unlock field on the region), name/tagline per
      `memory/narrative.md` (Forest row), difficulty ranges placed above Green Valley's
      (placeholder, flagged for 066); cards = existing encounters that fit the Forest row
      (e.g. Enemy_RustboundGolem, Enemy_BonewroughtSentinel, Enemy_HollowCrownRevenant,
      Ambush_IroncladRaider, Resource_AncientOak, Dungeon_BonewroughtDepths,
      Dungeon_HollowCrownCrypt) plus the shared Merchant_WanderingTrader and
      Tavern_TheTavern.
- [ ] Type weights for both regions follow the GDD card mix (mostly Combat, a minority of
      Treasure and Resource, occasional Merchant and Dungeon, and Ambush very rare —
      Miles wants Ambushes toned way down; placeholder values listed in the report for 066.
- [ ] Cards that fit neither region (frost, ember, cinder, sulfur, sunken) are in no
      region, so they leave the feed until their region exists; listed in the report.
- [ ] 051's validation helper passes for both regions (or each offender is listed and
      left for 063/066, not silently moved).
- [ ] `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/narrative.md (World table), memory/content.md
- May read: `docs/content/regions/Region_GreenValley.json`, `Assets/Resources/Encounters/`,
  `Assets/Scripts/Feed/RegionDefinition.cs`
- May write: `Assets/Resources/Regions/`

## Out of scope
- New cards, stat or loot changes (063), boss, key-item and Region Gate assets (058).

## Notes
- Parallel: pair with 055 (backend) or 050 (analyst).
- Question for Miles: the ~10 cards themed to later regions (Frostfang, Emberforge, Cinder Wisp, Sulfur Vent, Sunken Cistern/Cache, Frozen Ice Shelf, Frostbound Wraith) leave the feed until their regions exist (proposed), or go into the Forest for now? (resolved)
  - Answered (Miles, 2026-12-10): leave the feed
- Built: GV 24 cards, Forest 9; Validate() empty for both (batch run). GV weights Enemy 58/Resource 18/Treasure 8/Dungeon 6/Merchant 4/Tavern 3/Ambush 3; Forest Enemy 62/Resource 14/Dungeon 10/Merchant 5/Tavern 3/Ambush 2 (placeholders for 066). Forest ranges HP 100-300, dmg 11-25, XP 120-300 (placeholder; overlaps GV at dmg 11).
- Differs from economy table (tiers F there): Burrow Badger, Stonehorn Ram, Goblin Raiding Party, Grassy Quarry, Wild Herb Patch are in Green Valley per this spec (all inside GV ranges).
- In no region (off the feed): Enemy_Frostfang, Enemy_FrostTouchedWraith, Enemy_CinderWisp, Enemy_EmberforgeWarden, Dungeon_FrostfangHollow, Dungeon_EmberforgeRuins, Dungeon_SunkenCistern, Treasure_SunkenCache, Resource_FrozenCache, Resource_SulfurVent. Forest has no Treasure card, so no Treasure weight.
- Question for Miles: Forest has no Treasure card (Sunken Cache left the feed); add one for Forest in 063? (answered below)
  - Answered (Miles, 2026-12-10): yes
- [ ] (manual, Miles) Run tools/run-editmode-tests.sh or the suite in the Editor; headless run was blocked by your open Editor and MCP was down.
- Approved for merge (Miles, 2026-12-10).
