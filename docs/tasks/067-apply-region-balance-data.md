# 067 — Apply approved region balance and economy numbers to data

**Owner:** content-designer
**Size:** M
**Status:** todo
**GDD:** docs/gdd/GDD.md#feed-generation, #combat, #progression, #boss-types
**Depends on:** 065 (done), 066 (approved by Miles), 068 (for the boss-cooldown field)

## Goal
The game plays with the approved numbers: the economy table's data rows, 065's approved
"data" recommendations and 066's approved "data" rows are applied to the assets.

## Acceptance criteria
- [ ] 065 rows (`docs/balance/region-economy.md` section 5, approved by Miles 2026-12-11):
      - R1: GV card `baseXpReward` = round(current x 0.46); R2: Forest cards x 0.43.
      - R3: `Region_GreenValley.baseXpReward` range 20–65; R4: `Region_Forest` 50–125.
      - R5: GV `typeWeights` Enemy 54, Resource 22 (rest unchanged); R6: Forest Enemy 56,
        Resource 18, Dungeon 7 (rest unchanged). If 066 sets different weights, 066's win
        and the report says so.
      - R10: GV normal fights (RogueSlime, QuillbackBoar, MarshLeech, GriskGoblin,
        DewdropSlime, BurrowBadger) `lootTable.minItemCount` 0.
      - R11: `Dungeon_WidowsThicket` loot 2–3 items, bands 35/40/20/5/0.
      - R12: `Enemy_RogueSlime.goldReward` 4.
      - Badger, Ram, Goblin Raiding Party, Grassy Quarry and Wild Herb Patch stay in
        `Region_GreenValley` (Miles); no move.
- [ ] Not applied: R7's chance/guarantee change (replaced by the 30-card post-win
      cooldown, 068; set `Region_*.bossCooldownAfterWinCards` to 30 if 068 left it unset),
      R8 and R9 (dropped: the no-risk streak only lowers draw weight, rewards never shrink).
- [ ] Key-item rule (Miles: key items are required to upgrade gear to the highest tier
      and open no tier of their own): `WeaponUpgradeConfig.empowerCostByRarity[3]`
      (Relic → Exalted) = 12 of the region's material + 1 `RocPinion`; the four
      `Recipe_*Relic` key-item recipes keep a plain Relic output (no power edge).
- [ ] Economy table (`docs/balance/economy-table.md`) data rows: section 3b rewards for
      cards not covered by R1/R2, boss packages, potions (section 4: Restoration 15 as %
      once 068 lands, gold values), `WeaponUpgradeConfig` (Empower 3/5/8/12, reroll 2),
      `Recipe_*.goldCost` bands, `tools/content-pipeline/bands.json`.
- [ ] 066 rows (`docs/balance/region-combat.md`, PLACEHOLDER until 066 is approved): each
      fight card's `enemyHealth`/`enemyAttackDamage`/`enemyAttackSpeed`/`difficultyTier`,
      region difficulty ranges, `typeWeights`, `FeedTuning` pressure/Ambush numbers, boss
      HP/damage/speed/regen. Fill this list from 066's "data" rows before starting.
- [ ] The report lists every row skipped and why.
- [ ] `Server/data/` re-exported; region/boss validation and stale-data tests pass.
- [ ] A fresh `tools/run-balance-sim.sh` run (with `docs/balance/reference-loadouts.json`)
      is quoted in the report showing the targets hold: badge accuracy, 20–30 min session,
      region clear near GV ~63 / Forest ~98 min, boss attempts.
- [ ] `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/content.md
- May read: `docs/balance/`, `Assets/Resources/`, `tools/content-pipeline/bands.json`
- May write: `Assets/Resources/` (data only), `Server/data/`, `tools/content-pipeline/bands.json`

## Out of scope
- "Code" rows (068), new content, moving cards between regions.

## Notes
- Parallel: run after 068 (068 adds the cooldown field and the Restoration-% read).
  Not with another Unity agent.
- Question for Miles: "required to upgrade to the highest tier" is applied here as the Empower Relic → Exalted step needing 1 Roc Pinion (one ingredient list serves every region); should Relic crafts without a key item (Oakheart Cuirass, Elderroot Staff, Ironbolt Arbalest, Mossback Shield, Stormbough Recurve) also need one, and should the Forest's step use Golem Core instead?
