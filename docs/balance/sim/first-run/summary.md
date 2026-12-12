# Balance sim summary

Seed 12345, 100 runs per fight cell, 10 sessions per loadout/region/policy. Per-card rows: fights.csv; boss.csv; sessions.csv.

Assumptions: read 3.0s / skim 1.0s per card, fight = sim seconds x 1.0 + 8.0s, treasure 6.0s, session cap 240 min, boss attempts 10.0 min apart. Resource cards pay materials only (no XP/gold counted). Engage = fight everything not a Long Shot, boss at badge win >= 40%; Skim = Likely fights and Treasure/Resource only, never the boss.

## Region: green_valley

### Fights (Enemy/Ambush cards, mean over cards) by player HP

| Loadout | HP | Win rate | Fight s | HP lost | Badge = actual tier |
|---|---|---|---|---|---|
| L1 starter | 100% | 51% | 12.7 | 79.9 | 100% (12 cards) |
| L1 starter | 80% | 43% | 11.3 | 69.4 | 100% (12 cards) |
| L1 starter | 50% | 11% | 7.8 | 47.5 | 100% (12 cards) |
| L1 starter | 20% | 3% | 3.0 | 19.9 | 100% (12 cards) |
| L8 tempered | 100% | 100% | 0.1 | 0.1 | 100% (12 cards) |
| L8 tempered | 80% | 100% | 0.1 | 0.1 | 100% (12 cards) |
| L8 tempered | 50% | 100% | 0.1 | 0.1 | 100% (12 cards) |
| L8 tempered | 20% | 100% | 0.1 | 0.1 | 100% (12 cards) |
| L16 runed | 100% | 100% | 0.0 | 0.1 | 100% (12 cards) |
| L16 runed | 80% | 100% | 0.0 | 0.1 | 100% (12 cards) |
| L16 runed | 50% | 100% | 0.0 | 0.1 | 100% (12 cards) |
| L16 runed | 20% | 100% | 0.0 | 0.1 | 100% (12 cards) |

### Boss fight from full boss HP by player HP

| Loadout | HP | Win rate | Fight s | HP lost | Badge win | Badge ok |
|---|---|---|---|---|---|---|
| L1 starter | 100% | 0% | 8.4 | 100.0 | 0% | yes |
| L1 starter | 80% | 0% | 7.0 | 80.0 | 0% | yes |
| L1 starter | 50% | 0% | 3.9 | 50.0 | 0% | yes |
| L1 starter | 20% | 0% | 1.3 | 20.0 | 0% | yes |
| L8 tempered | 100% | 100% | 0.9 | 1.1 | 100% | yes |
| L8 tempered | 80% | 100% | 0.9 | 1.1 | 100% | yes |
| L8 tempered | 50% | 100% | 0.9 | 1.1 | 100% | yes |
| L8 tempered | 20% | 100% | 0.9 | 1.1 | 100% | yes |
| L16 runed | 100% | 100% | 0.5 | 0.8 | 100% | yes |
| L16 runed | 80% | 100% | 0.5 | 0.8 | 100% | yes |
| L16 runed | 50% | 100% | 0.5 | 0.8 | 100% | yes |
| L16 runed | 20% | 100% | 0.5 | 0.8 | 100% | yes |

### Boss attempts

| Loadout | Boss HP | Regen %/h | Damage per attempt | Attempts to kill | Killed in cap | Key chance | Kills for key | Attempts for key |
|---|---|---|---|---|---|---|---|---|
| L1 starter | 320 | 10.0 | 32 | 12.8 | 100% | 35% | 2.9 | 36.5 |
| L8 tempered | 320 | 10.0 | 320 | 1.0 | 100% | 35% | 2.9 | 2.9 |
| L16 runed | 320 | 10.0 | 320 | 1.0 | 100% | 35% | 2.9 | 2.9 |

### Sessions (minutes; "-" = never; counts are sessions that got there)

| Loadout | Policy | Max HP < 50% | Floor | Losses/h | Ambushes/h | XP/min | Gold/min | Region clear |
|---|---|---|---|---|---|---|---|---|
| L1 starter | Engage | 73.4 (10/10) | 90.6 (10/10) | 23.1 | 14.3 | 36.1 | 9.0 | - (0/10) |
| L1 starter | Skim | 48.0 (10/10) | 54.5 (10/10) | 40.1 | 36.4 | 28.2 | 9.1 | - (0/10) |
| L8 tempered | Engage | - (0/10) | - (0/10) | 0.0 | 0.0 | 280.4 | 83.5 | 3.5 (10/10) |
| L8 tempered | Skim | - (0/10) | - (0/10) | 0.0 | 12.1 | 319.7 | 56.7 | - (0/10) |
| L16 runed | Engage | - (0/10) | - (0/10) | 0.0 | 0.0 | 298.9 | 84.5 | 3.5 (10/10) |
| L16 runed | Skim | - (0/10) | - (0/10) | 0.0 | 11.5 | 319.0 | 55.8 | - (0/10) |

## Region: forest

### Fights (Enemy/Ambush cards, mean over cards) by player HP

| Loadout | HP | Win rate | Fight s | HP lost | Badge = actual tier |
|---|---|---|---|---|---|
| L1 starter | 100% | 0% | 7.8 | 100.0 | 100% (11 cards) |
| L1 starter | 80% | 0% | 6.1 | 80.0 | 100% (11 cards) |
| L1 starter | 50% | 0% | 3.7 | 50.0 | 100% (11 cards) |
| L1 starter | 20% | 0% | 1.0 | 20.0 | 100% (11 cards) |
| L8 tempered | 100% | 100% | 0.3 | 0.3 | 100% (11 cards) |
| L8 tempered | 80% | 100% | 0.2 | 0.3 | 100% (11 cards) |
| L8 tempered | 50% | 100% | 0.2 | 0.3 | 100% (11 cards) |
| L8 tempered | 20% | 100% | 0.3 | 0.3 | 100% (11 cards) |
| L16 runed | 100% | 100% | 0.1 | 0.2 | 100% (11 cards) |
| L16 runed | 80% | 100% | 0.1 | 0.2 | 100% (11 cards) |
| L16 runed | 50% | 100% | 0.1 | 0.2 | 100% (11 cards) |
| L16 runed | 20% | 100% | 0.1 | 0.2 | 100% (11 cards) |

### Boss fight from full boss HP by player HP

| Loadout | HP | Win rate | Fight s | HP lost | Badge win | Badge ok |
|---|---|---|---|---|---|---|
| L1 starter | 100% | 0% | 4.7 | 100.0 | 0% | yes |
| L1 starter | 80% | 0% | 3.4 | 80.0 | 0% | yes |
| L1 starter | 50% | 0% | 1.7 | 50.0 | 0% | yes |
| L1 starter | 20% | 0% | 0.1 | 20.0 | 0% | yes |
| L8 tempered | 100% | 100% | 1.7 | 1.9 | 100% | yes |
| L8 tempered | 80% | 100% | 1.7 | 1.9 | 100% | yes |
| L8 tempered | 50% | 100% | 1.7 | 1.9 | 100% | yes |
| L8 tempered | 20% | 100% | 1.8 | 1.9 | 100% | yes |
| L16 runed | 100% | 100% | 1.1 | 1.0 | 100% | yes |
| L16 runed | 80% | 100% | 1.1 | 1.1 | 100% | yes |
| L16 runed | 50% | 100% | 1.1 | 1.1 | 100% | yes |
| L16 runed | 20% | 100% | 1.1 | 1.1 | 100% | yes |

### Boss attempts

| Loadout | Boss HP | Regen %/h | Damage per attempt | Attempts to kill | Killed in cap | Key chance | Kills for key | Attempts for key |
|---|---|---|---|---|---|---|---|---|
| L1 starter | 700 | 10.0 | 26 | 54.7 | 97% | 30% | 3.3 | 182.3 |
| L8 tempered | 700 | 10.0 | 700 | 1.0 | 100% | 30% | 3.3 | 3.3 |
| L16 runed | 700 | 10.0 | 700 | 1.0 | 100% | 30% | 3.3 | 3.3 |

### Sessions (minutes; "-" = never; counts are sessions that got there)

| Loadout | Policy | Max HP < 50% | Floor | Losses/h | Ambushes/h | XP/min | Gold/min | Region clear |
|---|---|---|---|---|---|---|---|---|
| L1 starter | Engage | 31.3 (10/10) | 50.9 (10/10) | 18.4 | 18.4 | 7.3 | 5.8 | - (0/10) |
| L1 starter | Skim | 10.0 (10/10) | 15.0 (10/10) | 42.8 | 42.8 | 12.2 | 9.8 | - (0/10) |
| L8 tempered | Engage | - (0/10) | - (0/10) | 0.0 | 1.7 | 796.4 | 179.0 | 3.5 (10/10) |
| L8 tempered | Skim | - (0/10) | - (0/10) | 0.0 | 8.9 | 820.5 | 112.6 | - (0/10) |
| L16 runed | Engage | - (0/10) | - (0/10) | 0.0 | 1.7 | 757.6 | 173.9 | 3.5 (10/10) |
| L16 runed | Skim | - (0/10) | - (0/10) | 0.0 | 9.1 | 829.4 | 112.8 | - (0/10) |

