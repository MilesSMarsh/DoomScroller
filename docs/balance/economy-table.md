# Economy table v1 (Green Valley, Forest)

Owner: economy-balance-analyst. Numbers are proposals until 067/068 apply them; "current" is read from
the repo on 2026-12-10. Model: `docs/balance/tools/economy_model.py` (output saved in
`docs/balance/tools/model_output.txt`); current-asset dump: `docs/balance/tools/dump_encounters.py`.
Boss numbers (HP, damage, speed) are placeholders by Miles's decision; only rewards are set here.

## 1. Pacing decisions and assumptions (Miles, 2026-12-10)
- Each region is longer and harder than the last. Green Valley (GV) about 60 min; Forest about 1.6x that.
- Boss: drops a bunch of loot; its key item is a crafting component with only a chance to drop, needed to craft or
  upgrade gear to one tier: Roc Pinion (GV) for Runed, Golem Core (Forest) for Relic (Miles, 2026-12-11).
- Gear bands (Miles, 2026-12-11): levelling raises stats; gear climbs one tier per region. GV = Plain -> Tempered,
  Runed extremely rare; Forest = Tempered -> Runed, Relic extremely rare; no Exalted in either region. Target: at most
  about one rare-tier item (any source) over a typical region clear, boss farming included.
  A "Region Gate" card for the next region appears only after the region's boss is defeated (any HP). The boss
  respawns and is farmable, but after each win it can't appear again for 30 cards (Miles, 2026-12-11); the
  50%-max-HP key rule is dropped (Miles, resolved).
- Ambushes: none in a new account's first 30 encounters; none in the first 10 encounters after opening the
  game (resets at most hourly); none at the 20% floor (GDD); afterwards about 2% of cards.
- Card time (seconds, drives every per-minute figure): Enemy 25, Stretch 35, Ambush 25, Treasure 10,
  Dungeon 100 (whole run), Resource 12, Merchant 20, Tavern 15, skipped card 3.
- Feed mix: Enemy 50%, Stretch 5%, Resource 22%, Treasure 6%, Dungeon 4%, Merchant 5%, Tavern 6%, Ambush 2%.
  Share actually played: enemy 85%, stretch/resource 90%, merchant 60%, tavern 30%, rest 100%.
  Average 21.0 s per card, 2.85 cards/min.
- "Typical" = 90% average max HP (about 15% fight losses at -10% each against regen 1% of true max / 36 s).
  Session pacing: with a 85% win rate, max HP sags to about 70% after 20-30 min, so Inn/potions/regen
  breaks fall at that cadence (shared target with 066; 066 sets the win rates).
- XP curve (current code, `PlayerProgression`): 100 x (1 + 0.25 x (level-1)) to leave a level; 3 attribute
  points per level (`ProfileController.statPointsPerLevel`).

## 2. Region pacing targets (100% max HP unless noted)
| | Green Valley | Forest |
|---|---|---|
| Gold/min (100% / typical) | 18.3 / 16.5 | 36.6 / 32.9 |
| XP/min (100% / typical) | 58 / 52 | 108 / 97 |
| Materials/min (100% / typical) | 2.9 / 2.6 | 4.6 / 4.1 |
| Gear drops/min | 1.4 (Plain/Tempered) | 1.4 (Tempered/Runed) |
| Entry -> exit level | 1 -> 13 | 13 -> 28 |
| Time to clear (entry loadout to boss win above 50% max HP) | about 63 min (55 farm + 8 boss/village) | about 101 min (89 + 12) |
| Gold earned over region (typical) | about 1050 | about 3250 |
| Materials earned over region | about 140 | about 370 |
Forest vs GV: materials/min x1.60, gold x1.99, XP x1.87 (Forest strictly better to farm; clear time x1.61).
Enemy XP is halved on every card (Miles, resolved), which is why exit levels are 13 and 28 instead of 19 and 40.
All rewards are to be rebalanced later (Miles); section 3b lists a proposed value for every encounter.

### Reference loadouts (for 064 sim and 066)
Gear is spent on the weapon's primary scaling attribute (3 points/level, about 80% primary).
| Point | Level | Weapon (definition id, rarity) | Equipment (definition id, rarity) |
|---|---|---|---|
| GV entry | 1 | GriskSkinningKnife, Plain | HayfieldHelm Plain, GatepostBuckler Plain |
| GV exit | 13 | MeadowlarkShortbow (or BarnyardThrowingAxe), Tempered | HayfieldHelm Tempered, GatepostBuckler Tempered, BoarhideJerkin Tempered, HedgerowCharm Tempered |
| Forest entry | 13 | same as GV exit | same as GV exit |
| Forest exit | 28 | YewboughLongbow (or ElderrootStaff), Runed | AntlerbarkHelm Runed, OakheartCuirass Runed, MossbackShield Runed, HeartsapPendant Runed |
No reference loadout carries a rare-tier piece (Runed in GV, Relic in Forest); the rare tier is a bonus, not the target.
Assumption: Forest weapons/gear are the Forest-themed definitions; confirm region membership with 052/063.

## 3. Drop rates (`LootTable.percentByRarity` = Plain, Tempered, Runed, Relic, Exalted; items = min-max)
Current: nearly every encounter has empty percentByRarity (all-Plain fallback) and 1-1 items; Treasure_GlitteringChest
is 100/0/0/0/0; only enemy variants carry tables (see 063). Drops scale linearly with max HP (GDD, 20% floor).
Drop chance for a 0-1 table is 50% at 100% HP.
| Card role | GV bands | GV items | Forest bands | Forest items |
|---|---|---|---|---|
| Normal fight | 80/20/0/0/0 | 0-1 | 0/80/20/0/0 | 0-1 |
| Stretch fight | 55/44/1/0/0 | 1-2 | 0/55/44/1/0 | 1-2 |
| Ambush | 70/29/1/0/0 | 1-1 | 0/70/29/1/0 | 1-1 |
| Treasure | 60/39/1/0/0 | 1-2 | 0/60/39/1/0 | 1-2 |
| Dungeon final reward / treasure room | 45/53/2/0/0 | 2-3 | 0/45/53/2/0 | 2-3 |
| Solo boss | 30/65/5/0/0 | 4-6 | 0/30/65/5/0 | 5-7 |
Bands follow the gear rule in section 1 (Miles, 2026-12-11): the rare tier is 0-5%, the tier above it 0%. Dungeon room
loot (Treasure/Fight rooms with their own table) uses the dungeon-final row. Materials rolled from a loot table use the
same bands.
Asset/field: `EncounterData.lootTablePercentByRarity`, `LootTable.percentByRarity/minItemCount/maxItemCount`,
`Boss.percentByRarity` (Region json `soloBoss.percentByRarity`); 063 and 058 apply them.

### Gold and XP per card (`EncounterData.goldReward`, `baseXpReward`; 100% HP)
| Role | GV gold | Forest gold | GV XP (was) | Forest XP (was) |
|---|---|---|---|---|
| Normal fight | 6 (0-10, uneven) | 12 | 28 (55) | 52 (105) |
| Stretch fight | 16 | 32 | 50 (100) | 95 (190) |
| Ambush | 12 (15-20 / unset) | 24 | 45 (90) | 85 (170) |
| Treasure | 30 (30) | 60 | 40 (80) | 75 (150) |
| Dungeon final | 28 (10-80) | 55 | 70 (140) | 130 (260) |
| Resource node | 0 | 0 | 0 | 0 |
Data fix: `Dungeon_BonewroughtDepths.goldReward` 10000 is a typo (Miles, resolved), proposed 90 (later-region tier); `Enemy_Wolf` has 20 HP and
attack speed 0.1 (already flagged in the region json). `RewardGenerator.GoldPerXpRatio` 0.5 stays as the fallback only.


### 3b. Proposed rewards for every encounter asset (generated by `tools/encounter_rewards.py`)
Per-asset values = region/role base above, scaled by the enemy's HP against its role mean (clamped 0.75-1.35), so
each card's reward follows its difficulty. All values are at 100% max HP, XP already halved. Merchant_WanderingTrader,
Tavern_TheTavern and Landing_Blank pay nothing (gold 0, XP 0, no loot; unchanged). Tier L = later regions (Desert onward,
out of scope; provisional Forest x1.6 so existing cards stay sane). Tier assignment of cards outside the GV json list
(Dewdrop Slime, Grisk Goblin, Burrow Badger, Stonehorn Ram, Goblin Raiding Party, Grassy Quarry, Wild Herb Patch as GV,
Miles 2026-12-11; Frostfang, Wraith, Frostfang Hollow, Sunken Cistern/Cache and Ancient Oak/Frozen Cache as Forest).
The five GV cards keep their current gold/XP scale until 067 applies `region-economy.md` R1. Item counts apply through the
role's `minItemCount-maxItemCount`; Treasure and Dungeon materials come from the item rolls plus the resource tier rate.
Enemy_Wolf (20 HP, speed 0.1) is clamped at 0.75x until its retune.

| Asset | Tier | Role | Gold now > proposed | XP now > proposed | Items / materials (proposed) |
|---|---|---|---|---|---|
| Enemy_Wolf | GV | normal | 10 > 4 | 50 > 21 | gear 0-1 (bands per role, section 3) |
| Enemy_RogueSlime | GV | normal | 0 > 6 | 50 > 29 | gear 0-1 (bands per role, section 3) |
| Enemy_QuillbackBoar | GV | normal | 5 > 7 | 55 > 32 | gear 0-1 (bands per role, section 3) |
| Enemy_MarshLeech | GV | normal | 5 > 8 | 60 > 35 | gear 0-1 (bands per role, section 3) |
| Enemy_DewdropSlime | GV | normal | 4 > 7 | 60 > 32 | gear 0-1 (bands per role, section 3) |
| Enemy_GriskGoblin | GV | normal | 6 > 6 | 65 > 27 | gear 0-1 (bands per role, section 3) |
| Enemy_WidowSpider | GV | stretch | 8 > 16 | 85 > 50 | gear 1-2 (bands per role, section 3) |
| Ambush_Bandit | GV | ambush | unset > 10 | 80 > 38 | gear 1-1 (bands per role, section 3) |
| Ambush_HighwayCutthroat | GV | ambush | 15 > 14 | 100 > 50 | gear 1-1 (bands per role, section 3) |
| Dungeon_WidowsThicket | GV | dungeon | 28 > 28 | 140 > 70 | gear 2-3 (bands per role, section 3) |
| Treasure_GlitteringChest | GV | treasure | 30 > 30 | 80 > 40 | gear 1-2 (bands per role, section 3) |
| Resource_SturdyTree | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_LargeThicket | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_LargeBoulder | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_IronVein | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_SilverVein | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_WebbedHollow | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Enemy_Frostfang | F | normal | unset > 12 | 100 > 50 | gear 0-1 (bands per role, section 3) |
| Enemy_BurrowBadger | GV | normal | 7 > 10 | 80 > 45 | gear 0-1 (bands per role, section 3) |
| Enemy_StonehornRam | GV | normal | 8 > 14 | 95 > 60 | gear 0-1 (bands per role, section 3) |
| Enemy_FrostTouchedWraith | F | stretch | 14 > 32 | 150 > 95 | gear 1-2 (bands per role, section 3) |
| Ambush_GoblinRaidingParty | GV | ambush | 18 > 24 | 135 > 85 | gear 1-1 (bands per role, section 3) |
| Dungeon_FrostfangHollow | F | dungeon | 20 > 55 | 90 > 130 | gear 2-3 (bands per role, section 3) |
| Dungeon_SunkenCistern | F | dungeon | 25 > 55 | 130 > 130 | gear 2-3 (bands per role, section 3) |
| Treasure_SunkenCache | F | treasure | unset > 60 | 65 > 75 | gear 1-2 (bands per role, section 3) |
| Resource_AncientOak | F | resource | - | - | baseResourceYield default > 8; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_WildHerbPatch | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_FrozenCache | F | resource | - | - | baseResourceYield default > 8; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Resource_GrassyQuarry | GV | resource | - | - | baseResourceYield default > 5; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |
| Enemy_CinderWisp | L | normal | 10 > 17 | 110 > 75 | gear 0-1 (bands per role, section 3) |
| Enemy_RustboundGolem | L | normal | 12 > 21 | 120 > 90 | gear 0-1 (bands per role, section 3) |
| Enemy_EmberforgeWarden | L | stretch | 20 > 49 | 190 > 145 | gear 1-2 (bands per role, section 3) |
| Enemy_BonewroughtSentinel | L | stretch | 0 > 38 | 200 > 115 | gear 1-2 (bands per role, section 3) |
| Enemy_HollowCrownRevenant | L | stretch | 40 > 70 | 280 > 205 | gear 1-2 (bands per role, section 3) |
| Ambush_IroncladRaider | L | ambush | 20 > 38 | 180 > 135 | gear 1-1 (bands per role, section 3) |
| Dungeon_EmberforgeRuins | L | dungeon | 45 > 90 | 200 > 210 | gear 2-3 (bands per role, section 3) |
| Dungeon_BonewroughtDepths | L | dungeon | 10000 > 90 | 60 > 210 | gear 2-3 (bands per role, section 3) |
| Dungeon_HollowCrownCrypt | L | dungeon | 80 > 90 | 300 > 210 | gear 2-3 (bands per role, section 3) |
| Resource_SulfurVent | L | resource | - | - | baseResourceYield default > 12; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |

### Resource nodes (`EncounterData.baseResourceYield`, `secondaryResourceChance/Yield`)
| | GV | Forest |
|---|---|---|
| Primary yield per node (current 5 default) | 5 | 8 |
| Secondary chance / yield (current 0.1 / 1) | 0.10 / 1 | 0.15 / 1 |
| Materials/min | 2.9 | 4.6 (x1.60) |
Forest nodes should also yield the Forest's higher-tier materials (FrostShard, Sulfur, VenomSac...), set by 063.

### Boss reward packages (`Boss` fields in the region json; keys are not priced and never sold)
| | GV (Ulmar) | Forest |
|---|---|---|
| Gold (current 120) | 150 | 320 |
| XP (current 300; halved with all XP) | 200 | 450 |
| Loot items / bands | 4-6, 30/65/5/0/0 | 5-7, 0/30/65/5/0 |
| Key item chance per win (scaled by max HP) | 35% | 30% |
Key item is a crafting component, not an unlock: every craft or Empower to Runed needs 1 Roc Pinion, every craft or
Empower to Relic needs 1 Golem Core (Miles, 2026-12-11). Key items count at any rarity (068). The boss respawns and can be farmed, with a 30-card cooldown after
each win; the key chance applies every win. The Region Gate card appears only after
the first boss win and has no max-HP condition (Miles, resolved).

## 4. Potions (`Assets/Resources/Items/*.asset`)
| Field | Current | Proposed | Why |
|---|---|---|---|
| `Potion_Restoration.potionAmount` | 25 flat HP | 15 (percent of true max, needs code, 056) | 15% = 9 min of natural regen, a bit more than one loss (10%) |
| `Potion_Restoration.goldValue` | 20 | 25 | sell price; about 1.5 GV-minutes of income |
| `Potion_Revive.goldValue` | 40 | 40 | keep |
| `Potion_Revive.potionAmount` base % | 30 (+10/level, max 100) | 30 | keep |
| `VillageAlchemistView.BaseGoldCost / GoldCostPerLevel` | 15 / 10 | 20 / 15 | full 7-level track = 455 gold + 35 mats, about half of GV earnings |
| `BaseMaterialsCost / MaterialsCostPerLevel` | 2 / 1 | 2 / 1 | keep (35 mats total, 25% of GV mats) |
| `VillageTavernView.BaseRefillPrice / PricePerQualityLevel` | 8 / 4 | 10 / 5 | 3 Revives from empty = 30 gold, about 2 GV-minutes |
Tavern refill surcharge: +5 gold per upgrade level per potion (as above). Potions are never sold for real money.

## 5. Shop prices and roles
| Shop | Role | Field | Current | Proposed |
|---|---|---|---|---|
| Market | Steady baseline: gear in the current region's two tiers (GV Plain/Tempered, Forest Tempered/Runed), plus materials; never better than farming | `MarketGenerator.TierPrices` | 20/45/90 | 30/75/160 (Plain/Tempered/Runed; the region picks two) |
| | | `MarketGenerator.MaterialPrice` | 15 | 25 (farm gives 2.9/min, buying costs more than 1 GV-min each) |
| Wandering Merchant | Rare, premium: the region's top tier, with the rare tier (GV Runed, Forest Relic) at 5% of stock; never Exalted | `WanderingMerchantGenerator.PriceMarkup` | 2.5 | 3.0 (with new goldValue: Runed 165, Relic 300) |
| Blacksmith (craft) | Turns materials and gold into the exact item chosen | `Recipe_*.goldCost`, `bands.json recipes.goldCost` | Plain 8-20, Tempered 25-28, Runed 30-35, Relic 50-80, Exalted 150 | Plain 10-25, Tempered 25-45, Runed 30-55, Relic 60-110 (no Exalted recipes) |
| Blacksmith (Empower) | Raises a weapon one rarity | `WeaponUpgrader.EmpowerGoldMultiplierByRarity` | 1.5/2.5/4/6 x goldValue | keep: with new goldValue 18/75/220 gold (Relic > Exalted locked) |
| | | `WeaponUpgradeConfig.empowerCostByRarity` | empty (no materials) | Plain > Tempered: 3 GV material; Tempered > Runed: 5 material + 1 Roc Pinion; Runed > Relic: 8 Forest material + 1 Golem Core; Relic > Exalted: locked (`maxEmpowerRarity` Relic, 068) |
| Blacksmith (Reroll) | Rerolls a weapon's abilities | `WeaponUpgrader.RerollGoldMultiplier` | 1.5 | keep (18/45/82/150/270); `rerollIngredients` 2 of the region's material |
| Item sell value | | `RewardGenerator.RarityGoldValue` | 12/20/35/55/85 | 12/30/55/100/180 |
| Equipment power | | `RewardGenerator.RarityPower` | 8/14/22/34/50 | keep |
| Pipeline band | | `bands.json equipmentPower` | RarityPower +/-40% (provisional) | confirmed: 5-11, 8-20, 13-31, 20-48, 30-70 |
Alchemist role: potion quality upgrades (see section 4). Tavern: Revive refills and Inn rest.
Weapon base damage comes from `RarityPower` (unchanged); `bands.json weaponDamage` stays as measured.

## 6. No-farming streak (`054`)
Rewards never shrink (Miles, 2026-12-11). Each no-risk card played back to back (Treasure, Resource) lowers
Treasure/Resource draw weight only (`FeedTuning.noRiskDropPerPlay` / `noRiskStreakFloor`); skipping a card does not
reset the run; a real fight at or above `pressureResetMinTier` resets it. No payout multiplier.

## 7. Model summary (model_output.txt)
GV 63 min clear, Forest 101 min (1.61x); exit levels 13 and 28 with halved XP. Alchemist full track 455 gold/35 mats; Empower 18/75/220 (Relic > Exalted locked);
Tavern refill 30 gold = 1.8 GV-minutes; Restoration 15% = 9.0 min of regen.
