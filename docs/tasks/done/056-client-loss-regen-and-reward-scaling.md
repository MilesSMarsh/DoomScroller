# 056 — Client: GDD loss/regen mirror and rewards that scale with max HP

**Owner:** gameplay-engineer
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#combat (Loss, Rewards scale with max HP, Regeneration)
**Depends on:** 055

## Goal
The client matches the server's 10% loss and 1%/36 s regen, and gold, XP and drop rates
shrink in line with current max HP, so a debuffed player earns visibly less.

## Acceptance criteria
- [x] `PlayerHealth.DefeatPenaltyFraction` = 0.10 of true max, additive, nothing lost at
      the floor; the client regen mirror is 1% of true max per 36 s (the serialized
      values on `ProfileController` in SampleScene updated, or moved to code defaults that
      match the server). Device-resolved fights (fallbacks, dungeon rooms) use the same
      rule.
- [x] The pending-fight replay rebuilds start HP with the 10% penalty (today it assumes
      25%); no other hardcoded 25% remains.
- [x] Plain C# `Progression/RewardScaling.Factor(currentMax, trueMax)` = currentMax /
      trueMax (so 0.9 at 90%, 0.2 at the floor). Applied to XP, gold, and item drops from
      every reward source (fight chests, Treasure, Dungeon rooms and final reward,
      Resource-node materials): the rolled item count is kept per item with probability =
      factor, at least zero. The card reward line shows the scaled XP and gold.
- [x] Applied once, in one place per reward path, and composes with 054's streak
      multiplier if 054 has merged (multiply).
- [x] EditMode tests: penalty sequence; floor; factor values; scaled XP/gold; item keep
      rate within ±2% of the factor over 10k seeded rolls; pending replay start HP. Full
      `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/systems.md (Health, loss and regen; Combat; Loot and items)
- May read: `Assets/Scripts/Progression/PlayerHealth.cs`, `RewardGenerator.cs`,
  `MaterialGenerator.cs`, `Assets/Scripts/Inventory/ProfileController.cs`,
  `Assets/Scripts/Encounters/` (reward paths, `CombatResolutionView.ShowPending`),
  `Assets/Scripts/Feed/FeedCardView.cs` (reward line), `Assets/Scenes/SampleScene.unity`
  (ProfileController values only), related tests
- May write: those files (reward-scaling hooks only in views), `Assets/Tests/EditMode/`

## Out of scope
- Server numbers (055), Inn offline multiplier, Restoration as % of true max (067 applies
  the economy table's value), economy numbers.

## Notes
- Parallel: pair with 059 (backend) or an analyst. Can build alongside 055; merge
  after it.
- Streak multiplier (054) is not in the tree; when it merges, multiply it with `RewardScaling.Factor` at the same grant points (CombatResolutionView, DungeonStepPageView, ResourceEncounterView).
- Card reward line now also shows scaled gold for Enemy/Ambush/Treasure.
- [x] (manual, Miles) In the Editor: lose a fight, check the card XP/gold line and chest shrink, and the HP bar regens ~1%/36 s.
- Approved for merge (Miles, 2026-12-11).
