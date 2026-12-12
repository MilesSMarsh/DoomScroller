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
      - R11: `Dungeon_WidowsThicket` loot 2–3 items (bands: see the gear-tier rows below,
        which replace R11's 35/40/20/5/0).
      - R12: `Enemy_RogueSlime.goldReward` 4.
      - Badger, Ram, Goblin Raiding Party, Grassy Quarry and Wild Herb Patch stay in
        `Region_GreenValley` (Miles); no move.
- [ ] Not applied: R7's chance/guarantee change (replaced by the 30-card post-win
      cooldown, 068; set `Region_*.bossCooldownAfterWinCards` to 30 if 068 left it unset),
      R11's bands (replaced by the gear-tier rows), economy-table section 3 bands from
      before 2026-12-11 (the table now carries the gear-tier rows),
      R8 and R9 (dropped: the no-risk streak only lowers draw weight, rewards never shrink).
- [ ] Gear tiers by region (GDD #progression, Miles 2026-12-11): GV gear is
      Plain→Tempered with Runed extremely rare; Forest is Tempered→Runed with Relic
      extremely rare; no Exalted in either. `lootTable.percentByRarity` per card
      (Plain/Tempered/Runed/Relic/Exalted; item counts unchanged unless a row above says so):
      - GV normal (Wolf, RogueSlime, QuillbackBoar, MarshLeech, GriskGoblin, DewdropSlime,
        BurrowBadger): 80/20/0/0/0. Today RogueSlime, QuillbackBoar, GriskGoblin,
        DewdropSlime, BurrowBadger drop Relic and Exalted; Wolf, MarshLeech drop Runed/Relic.
      - GV stretch (WidowSpider, StonehornRam): 55/44/1/0/0 (today 3% Relic).
      - GV ambush (Bandit, HighwayCutthroat, GoblinRaidingParty): 70/29/1/0/0 (Cutthroat and
        Raiding Party drop Relic/Exalted today).
      - `Treasure_GlitteringChest`: 60/39/1/0/0.
      - `Dungeon_WidowsThicket` card 45/53/2/0/0 and its treasure room (today 40/35/20/5/0)
        45/53/2/0/0.
      - `Boss_UlmarStormRoc`: 30/65/5/0/0 (today 10/30/35/20/5); `keyItemRarity` Runed.
      - Forest normal (RustboundGolem, BonewroughtSentinel, ThornbarkTreant, GreyhideBear,
        BrindlePanther, BarrowboneArcher): 0/80/20/0/0.
      - Forest stretch (HollowCrownRevenant, LichenGolem, ElderbarkTreant): 0/55/44/1/0
        (Exalted today).
      - Forest ambush (IroncladRaider, GreywoodWolfPack): 0/70/29/1/0.
      - `Treasure_RootboundStrongbox`: 0/60/39/1/0 (Exalted today).
      - `Dungeon_BonewroughtDepths`, `Dungeon_HollowCrownCrypt` cards 0/45/53/2/0 (today
        15/35/32/15/3); the Crypt's treasure room (today 0/0/20/50/30) 0/45/53/2/0.
      - `Boss_TorvunRootbackGolem`: 0/30/65/5/0 (today 0/15/40/33/12); `keyItemRarity` Relic.
      - Region json (`docs/content/regions/`) `soloBoss.percentByRarity` matches the asset.
- [ ] Key-item recipes and costs (068 makes key items count at any rarity and adds the
      Empower cap):
      - `Recipe_MeadowlarkShortbowRelic` → rename `Recipe_MeadowlarkShortbowRuned`,
        `outputRarity` Runed, gold 55, keeps 1 `RocPinion`. `Recipe_HedgerowCharmRelic` →
        `Recipe_HedgerowCharmRuned`, Runed, gold 50, keeps 1 `RocPinion`. Rename inside Unity
        so the GUID and `recipeId` stay (saves keep their crafted ids).
      - `Recipe_GolembreakerMaulRelic`, `Recipe_HeartsapPendantRelic` stay Relic with 1
        `GolemCore` (already so).
      - Add 1 `RocPinion` to every other Runed recipe: AntlerbarkHelm, BarrowlightLantern,
        CairnSlingstaff, GnarlrootQuarterstaff, GolembreakerMaul, HeartsapPendant,
        RootstrideBoots, ThornwoodBoarspear, YewboughLongbow.
      - Add 1 `GolemCore` to every other Relic recipe: ElderrootStaff, IronboltArbalest,
        MossbackShield, OakheartCuirass, StormboughRecurve.
      - `WeaponUpgradeConfig.empowerCostByRarity` (index = current rarity): [0] 3 of one GV
        material (e.g. `IronOre`); [1] 5 of a material both regions yield at Tempered + 1
        `RocPinion`; [2] 8 of one Forest material (e.g. `AgedTimber`) + 1 `GolemCore`;
        [3] empty (locked by `maxEmpowerRarity` Relic, 068). `rerollIngredients` 2 of a
        material both regions yield. Name the chosen materials in the report.
      - The report lists, per Runed/Relic recipe, where each ingredient is obtainable at
        that rarity (materials must match the crafted rarity); any that aren't go in Notes
        as a question.
- [ ] Economy table (`docs/balance/economy-table.md`) data rows: section 3b rewards for
      cards not covered by R1/R2, boss packages, potions (section 4: Restoration 15 as %
      once 068 lands, gold values), `WeaponUpgradeConfig` (Empower 3/5/8/12, reroll 2),
      `Recipe_*.goldCost` bands, `tools/content-pipeline/bands.json` (no Exalted
      recipe bands; Exalted stays out of GV/Forest content).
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
- May write: `Assets/Resources/` (data only), `Server/data/`, `tools/content-pipeline/bands.json`,
  `docs/content/regions/` (boss bands only)

## Out of scope
- "Code" rows (068), new content, moving cards between regions.

## Notes
- Parallel: run after 068 (068 adds the cooldown field, the Restoration-% read, the
  key-item rarity rule and the Empower cap).
  Not with another Unity agent.
- Question for Miles: every Runed craft/Empower needs a Roc Pinion, so Forest players (whose standard tier is Runed) must farm the GV boss (35%, 30-card cooldown) for each Runed piece; keep that, or should Forest content also drop Roc Pinions? (answered below)
  - Answered (Miles, 2026-12-11): for now yes will change later
