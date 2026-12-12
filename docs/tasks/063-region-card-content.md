# 063 — Region card content: fill the Forest, clean up Green Valley, key-item recipes

**Owner:** content-designer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#feed-generation (Card mix, stretch cards, Resets and return trips), #encounter-types
**Depends on:** 050, 052, 054, 058

## Goal
Both regions have a full, varied card set at the right difficulty, with stretch cards at
the top of each range, so a session in either region feels like its own place; and each
boss's key item is a strong Blacksmith ingredient worth farming the boss for.

## Acceptance criteria
- [ ] Forest reaches at least: 8 Enemy, 2 Ambush, 4 Resource, 1 Treasure, 1 Dungeon
      (Merchant and Tavern shared). New cards follow `memory/narrative.md` (Forest row:
      tree people, golems, large predators, skeletons), use Forest-themed loot from the
      existing catalog, and sit inside the Forest's ranges.
- [ ] Every fight card in both regions has a `difficultyTier` (054): 2–3 Stretch cards
      per region at the top of its range with better rarity odds, a few Easy, the rest
      Base.
- [ ] Green Valley placeholders fixed with economy-table (050) values: `Enemy_Wolf`
      (100% Exalted loot, 0.1 attack speed), `Dungeon_BonewroughtDepths` (100% Exalted,
      10,000 gold) if it stays in the Forest, `Ambush_Bandit` and any in-region card with
      no `percentByRarity`. Rename `Enemy_MarshLeech`'s title for the valley (region JSON
      note) only if the brief allows.
- [ ] Forest resource nodes yield more per minute than Green Valley's (050's curve).
- [ ] Key-item recipes: the Roc Pinion and Golem Core (058) are each an ingredient in at
      least 2 `RecipeDefinition`s for existing region-themed weapons or equipment, authored
      at the key item's `keyItemRarity` (crafting matches ingredient rarity to output
      rarity) so the output is among the strongest craftable in that region; prerequisites
      hook into the existing recipe tree; gold costs from the economy table's Blacksmith
      bands. Listed in the report.
- [ ] Ambush cards keep a very low draw weight (Miles: toned way down); weights stay
      placeholders for 066.
- [ ] Gold, XP and loot bands follow `docs/balance/economy-table.md`; combat stats are
      in-range placeholders flagged for 066.
- [ ] Region assets updated, `Server/data/` re-exported; 051/057 validation and
      `tools/run-editmode-tests.sh` pass.

## Context
- Memory: memory/narrative.md, memory/content.md
- May read: `docs/balance/economy-table.md`, `docs/content/regions/Region_GreenValley.json`,
  `Assets/Resources/` (Encounters, Regions, WeaponDefinitions, EquipmentDefinitions,
  MaterialDefinitions, RecipeDefinitions), `Assets/Editor/EncounterCreatorWindow.cs`,
  `Assets/Editor/EquipmentMenuWindow.cs` (recipe authoring)
- May write: `Assets/Resources/Encounters/`, `Assets/Resources/Regions/`,
  `Assets/Resources/RecipeDefinitions/` (new key-item recipes only), `Server/data/`

## Out of scope
- New weapons, equipment or materials; new encounter types; card art beyond existing
  placeholders; Should regions.

## Notes
- Parallel: pair with 059 (backend) or an analyst; not with another Unity agent.
- Question for Miles: author the Forest cards by hand with the content-designer (this spec), or first extend `tools/content-pipeline/` to run the region and encounters stages for region 2 (tooling work; no owner specced)? (resolved: hand-authored)
  - Answered (Miles, 2026-12-10): have the agent author everything to start
- Approved for merge (Miles, 2026-12-11).
