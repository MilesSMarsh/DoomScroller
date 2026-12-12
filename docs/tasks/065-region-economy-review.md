# 065 — Region economy review: pacing and resource efficiency per region

**Owner:** economy-balance-analyst
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#feed-generation (Resets and return trips), #progression, #boss-types
**Depends on:** 050, 058, 063, 064

## Goal
The authored Green Valley and Forest content actually hits the economy table's pacing
(Green Valley about an hour to clear, each later region longer), with the Forest the
better place to farm, and every miss has a concrete fix.

## Acceptance criteria
- [x] `docs/balance/region-economy.md`: per region, expected gold/min, XP/min and
      materials/min at 100% and 50% max HP (from 064's session table and the loot tables),
      versus the 050 targets; Forest strictly more efficient than Green Valley per minute
      for every material it shares with it.
- [x] Region clear time per region from 064's session table against
      `docs/balance/economy-table.md` (GV about 63 min, Forest about 98 min); each region
      longer than the one before.
- [x] Boss reward check per region (gold, XP, loot package, key-item chance 35% GV / 30%
      Forest) against the economy table: expected kills to get the key item, and the value
      of the 063 key-item recipes against that effort; the no-risk streak multipliers in
      `FeedTuning` against the table.
- [x] Recommendations as rows: asset/field (or code constant), current, proposed, why,
      with each change marked "data" (067) or "code" (068).
- [x] `docs/balance/reference-loadouts.json` matches the 050 entry/exit loadouts.

## Context
- Memory: memory/content.md
- May read: `docs/balance/`, `Assets/Resources/Encounters/`, `Regions/`, `FeedTuning.asset`,
  `MaterialDefinitions/`, `RecipeDefinitions/`, `Items/`, the latest
  `docs/balance/sim/*/summary.md`
- May write: `docs/balance/region-economy.md`, `docs/balance/reference-loadouts.json`,
  `docs/balance/tools/`

## Out of scope
- Editing assets or code; combat stats (066).

## Notes
- Parallel: read-only; runs alongside 066 (the combat analyst uses Unity, this doesn't).
  It needs a 064 session run; ask the combat analyst's run or run the tool yourself only
  when no Unity agent is active.
- Per-minute figures come from `docs/balance/tools/region_economy.py` (analytic, from assets), not the sim: its first run uses placeholder loadouts. Sim runs needed are listed in region-economy.md section 6; reference-loadouts.json now holds the 050 loadouts (GV entry, GV exit / Forest entry, Forest exit), so 066 should check it is not overwriting them.
- Question for Miles: the no-risk streak was built as a draw-weight cut with full rewards, but the GDD and the table say no-risk cards pay less; add the payout multiplier (R8) and soften the weight cut (R9)? (answered below)
  - Answered (Miles, 2026-12-11): no, update the gdd with new info
- Question for Miles: keep Badger, Ram, Goblin Raiding Party, Grassy Quarry and Wild Herb Patch in Green Valley (recommended; their HP fits GV) and update the table, or move them to the Forest and rework their stats? (answered below)
  - Answered (Miles, 2026-12-11): keep
- Question for Miles: should the Roc Pinion / Golem Core Relic recipes give an output stronger than the plain Relic craft (Oakheart Cuirass Relic needs no key item), or is the key item only a different route? (answered below)
  - Answered (Miles, 2026-12-11): boss items should be required to upgrade to highest tier but not a new tier
- Question for Miles: after a boss win it respawns at full HP and returns every about 13 cards; is it meant to be farmable at that rate, or should it return rarely (R7 proposes about every 23 cards)? (answered below)
  - Answered (Miles, 2026-12-11): after a boss win there should be a 30 card cooldown before its seen again
- Approved for merge (Miles, 2026-12-11).
