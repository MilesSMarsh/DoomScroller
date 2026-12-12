# Region economy review (task 065)

Owner: economy-balance-analyst. Targets: `docs/balance/economy-table.md` sections 2-3 (050). Numbers come from
`docs/balance/tools/region_economy.py` (reads the committed assets; output in `tools/region_economy_output.txt`).
It is an analytic model, not a sim: type draw by Region `typeWeights`, uniform over a region's cards of that type, card
seconds from table section 1 (Dungeon 100 s, Resource 12 s), rewards linear in max HP (`RewardScaling`), Resource
nodes counted at every threshold (best case; first-threshold-only floor given where it matters). **The 064 sim could not
be used for per-minute figures**: `docs/balance/sim/first-run` has placeholder L8/L16 loadouts that win 100% (region clear
3.5 min), and its session table has no materials column and counts no Resource gold/XP. Runs needed: see the end.

## 1. Per-minute yield and clear time

Authored state today (XP not yet halved; 24 GV cards and 20 Forest cards as assigned in the region assets):

| | GV now | GV target | Forest now | Forest target |
|---|---|---|---|---|
| Gold/min 100% / 50% | 20.0 / 10.0 | 18.3 | 42.8 / 21.4 | 36.6 |
| XP/min 100% / 50% | 125 / 63 | 58 | 244 / 122 | 108 |
| Materials/min 100% / 50% (floor) | 2.26 / 1.13 (1.51) | 2.9 | 3.16 / 1.58 (2.13) | 4.6 |
| Clear (farm at 90% + boss/village) | 25 + 8 = 33 min | 63 | 39 + 12 = 51 min | 98-101 |

XP was not halved: every card still carries the pre-halving XP (Wolf 50, Elderbark 280), so both regions clear in about half
the target time. Gold is already on the table's scale (within +9% GV, +17% Forest).

Proposed state (rows in section 5; same model):

| | GV | GV target | Forest | Forest target |
|---|---|---|---|---|
| Gold/min 100% / 90% / 50% | 19.8 / 17.8 / 9.9 | 18.3 | 43.2 / 38.9 / 21.6 | 36.6 |
| XP/min 100% / 90% / 50% | 56.2 / 50.6 / 28.1 | 58 | 111.7 / 100.5 / 55.9 | 108 |
| Materials/min 100% / 90% / 50% | 2.83 / 2.55 / 1.42 | 2.9 | 4.47 / 4.02 / 2.24 | 4.6 |
| Clear time | 56 + 8 = 64 min | 63 | 86 + 12 = 98 min | 98 |

Forest vs GV (proposed): materials x1.58, gold x2.18, XP x1.99, clear x1.53 (each region longer than the one before).
Shared materials per minute (best case, 100% HP), Forest strictly higher for every one, now and proposed:

| Material | GV now | Forest now | GV proposed | Forest proposed |
|---|---|---|---|---|
| Stone | 0.40 | 0.69 | 0.50 | 0.97 |
| Coal | 0.15 | 0.21 | 0.19 | 0.29 |
| Healing Herbs | 0.30 | 0.69 | 0.38 | 0.97 |
| Spider Silk | 0.25 | 0.62 | 0.31 | 0.88 |
| Arcane Gem | 0.05 | 0.14 | 0.06 | 0.19 |

Forest-only: Aged Timber 0.75 (now), Venom Sac 0.07. The materials gap today (x1.40, below the table's x1.60) comes from the
Forest's 10% Dungeon weight (100 s each stretches the average card to 28.7 s) and its Resource weight 14 against GV's 18.
Resource payout is the node's `resourceThresholds` (damage in the 10 s timer), not `baseResourceYield`; the table's
"baseResourceYield 5 / 8" rows are obsolete and 063's node amounts (GV 5 + 1, Forest 8 + 2 + 1) already give the x1.5-1.6 per node.

## 2. Open 063 notes, resolved

- **XP vs halved XP.** Region ranges (`baseXpReward` GV 50-140, Forest 120-300) were authored for the unhalved scale and
  every card sits inside them, so 063 is internally consistent but off the table. Halving needs the ranges to move with it,
  or 051/057 validation fails: recommendation rows R1-R4 (GV card XP x0.46, Forest x0.43, ranges GV 20-65, Forest 50-125).
  Boss XP (200 / 450) is already on the halved scale and stays.
- **Five cards the table put in the Forest still sit in Green Valley** (Burrow Badger, Stonehorn Ram, Goblin Raiding Party,
  Grassy Quarry, Wild Herb Patch). Moving them lowers Forest materials/min to 2.7 and fails the Forest HP range (their
  65-100 HP is below Forest min 100). Recommendation: keep them in Green Valley and update table 3b tiers to GV (they are
  among the region's 24 cards; GV numbers above already include them). `docs/balance/tools/region_economy_moved_output.txt`
  holds the moved variant for reference.
- Not in either region (unreachable, ignored here): Frostfang, Frost-Touched Wraith, Frostfang Hollow, Sunken Cistern,
  Sunken Cache, Frozen Cache, plus Desert-tier cards.

## 3. Boss rewards and key items

| | GV (Ulmar) | Forest (Torvun) | Table |
|---|---|---|---|
| Gold / XP | 150 / 200 | 320 / 450 | matches |
| Loot | 4-6 items, 10/30/35/20/5 | 5-7, 0/15/40/33/12 | matches |
| Loot value at current / proposed `RarityGoldValue` | 174 / 292 | 272 / 487 | |
| Key item chance | 35% | 30% | matches |
| Kills for key (mean) at 100 / 90 / 50% HP | 2.9 / 3.2 / 5.7 | 3.3 / 3.7 / 6.7 | |

- **Attempts per kill** can't be taken from 064 (placeholder loadouts: 1.0 attempts; L1 12.8 GV / 54.7 Forest). Boss
  combat numbers are 066's and placeholders; the economy question is cadence.
- **Boss cadence makes the boss the best farm.** Region `bossChancePerCard` 0.05 with guarantee after 20 cards puts a boss
  card every about 13 cards (5 min GV, 6 min Forest), and a win respawns it at full HP. One kill is worth about
  324 gold-equivalent in GV (150 gold + loot) against 20 gold/min of farming: about 65/min, 3x the region rate before the key
  item. Recommended R7: chance 0.03, guarantee 40 (boss about every 23 cards, 9-11 min; kill about 1.2-1.4x farm income).
  Key item then takes about 30 min GV / 40 min Forest of boss visits (about half a region), fine for an optional strong
  component. If the sim shows boss attempts are cheap after the first win, lower further (R7 alternative: code, guarantee only before the first win).
- **Key-item recipes (063)** all output Relic: Hedgerow Charm 85 g, Meadowlark Shortbow 90 g (Roc Pinion x1), Golembreaker Maul 110 g,
  Heartsap Pendant 105 g (Golem Core x1). Gold is inside the table's Relic band (60-110). Value: one key item = about 3.2
  (GV) / 3.7 (Forest) boss kills = about 1000 / 2200 gold-equivalent of loot already earned, so the craft is a reward, not a grind
  tax. But Relic is also craftable without a key item (Oakheart Cuirass Relic, 75 g), so "strongest craftable" holds only
  if the key recipes' outputs get a power edge (question for Miles). Fine at 85-110 g; no cost change.

## 4. Other table checks

- **No-risk streak (054) does not match table section 6 or the GDD.** `FeedTuning.noRiskDropPerPlay` 0.15 and
  `noRiskStreakFloor` 0.02 cut Treasure/Resource draw weight (1 - 0.15 x plays, floor 0.02) and "rewards never shrink";
  the table specified a payout multiplier 1 / 1 / 0.8 / 0.6 / 0.45 / 0.35. Today a 6-play streak makes nodes appear at
  10% weight but pays in full; the GDD says no-risk cards pay less. R8 (code) adds the payout multiplier; R9 relaxes the weight floor
  so Resource nodes don't vanish (floor 0.02 stalls the materials economy after 7 plays).
- **Drop-count mismatch (GV):** Rogue Slime, Boar, Leech, Grisk Goblin, Dewdrop Slime and Burrow Badger are 1-1 items
  (always drop); the table says 0-1 for normal fights (50% at 100% HP). `Dungeon_WidowsThicket` is 1-1, table 2-3.
  Forest normal fights are 0-1 as specified.
- `Enemy_RogueSlime` pays 0 gold (table 6); Wolf is 20 HP (flagged to 066).
- Swipe-pressure / ambush grace numbers belong to 066.

## 5. Recommendations

| # | Asset / field | Current | Proposed | Why | Kind |
|---|---|---|---|---|---|
| R1 | GV cards `baseXpReward` (Enemy, Ambush, Treasure, Dungeon in `Region_GreenValley`) | 40-140 (e.g. Wolf 50, Spider 110, Thicket 140) | round(current x 0.46): Wolf 23, Spider 51, Thicket 64, Chest 18, Bandit 37 | halved XP (Miles); GV XP/min 125 to 56, clear 33 to 64 min | data |
| R2 | Forest cards `baseXpReward` | 75-280 | round(current x 0.43): Rustbound 52, Treant 120, Strongbox 32, Dungeons 56 | Forest XP/min 244 to 112, clear 51 to 98 min | data |
| R3 | `Region_GreenValley.baseXpReward` range | 50-140 | 20-65 | validation must follow the halved cards | data |
| R4 | `Region_Forest.baseXpReward` range | 120-300 | 50-125 | same | data |
| R5 | `Region_GreenValley.typeWeights` | Enemy 58, Resource 18, Treasure 8, Dungeon 6, Merchant 4, Tavern 3, Ambush 3 | Enemy 54, Resource 22 (rest same) | GV materials/min 2.26 to 2.83 (target 2.9); coordinate with 066 (owns the mix) | data |
| R6 | `Region_Forest.typeWeights` | Enemy 56, Resource 14, Dungeon 10, Treasure 6, Merchant 5, Tavern 3, Ambush 2 | Enemy 56, Resource 18, Dungeon 7 (rest same) | Forest materials/min 3.16 to 4.47 (x1.58 of GV); 10% Dungeon at 100 s is the biggest time sink; coordinate with 066 | data |
| R7 | `Region_*.bossChancePerCard` / `bossGuaranteeAfterCards` | 0.05 / 20 | 0.03 / 40 | boss every 13 cards pays 3x farming; about 1.3x at the proposal | data |
| R8 | No-risk streak payout (`SwipePressure`/streak tracker, `FeedTuning`) | draw weight only, rewards never shrink | payout multiplier array 1.00, 1.00, 0.80, 0.60, 0.45, 0.35 (play 6+) on gold, XP, materials and drop chance of Resource/Treasure/Merchant sale | GDD: no-risk cards pay less; table section 6 | code |
| R9 | `FeedTuning.noRiskStreakFloor` / `noRiskDropPerPlay` | 0.02 / 0.15 | 0.35 / 0.10 (only if R8 is applied) | the payout cut is the penalty; frequency cut stays gentle | data |
| R10 | GV normal-fight `lootTable.minItemCount` (RogueSlime, Boar, Leech, Grisk, Dewdrop, Badger) | 1 | 0 | table: 0-1 (50% drop) | data |
| R11 | `Dungeon_WidowsThicket` loot min/max items, bands | 1-1, 28/34/26/10/2 | 2-3, 35/40/20/5/0 | table 3 GV dungeon row | data |
| R12 | `Enemy_RogueSlime.goldReward` | 0 | 4 | table gives every fight gold | data |
| R13 | `economy-table.md` 3b tiers | Badger, Ram, Raiding Party, Grassy Quarry, Wild Herb Patch listed Forest | list as GV | cards stay in GV (HP fits region ranges) | table (mine) |

Gold needs no change (GV +8%, Forest +18% over table; trimming Dungeon_*/Strongbox gold to 45/50 gives Forest +12%, optional).

## 6. Sim runs I need (not run: Unity is in use by 066)
1. After 066 lands its stats and R1-R7 are applied: `tools/run-balance-sim.sh` with the new `docs/balance/reference-loadouts.json`
   (GV entry L1, GV exit/Forest entry L13, Forest exit L28), engage and skim, both regions, to replace section 1 with
   measured XP/min, gold/min and region clear.
2. Sessions table needs a materials/min column and Resource/Dungeon XP and gold counted (tool change, 064).
3. A session start at 50% max HP (or a reward-factor option) to confirm the linear halving at 50%.
4. `boss.csv` at the exit loadouts for attempts per kill and minutes per kill (feeds R7).
