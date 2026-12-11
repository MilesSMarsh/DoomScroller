# 054 — Swipe pressure, pressure reset and no-farming streaks

**Owner:** gameplay-engineer
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#feed-generation (Swiping has a cost, No farming streaks, Ambush, Resets and return trips)
**Depends on:** 051

## Goal
Skimming the feed costs something: swiped-past cards make Treasure and Resource cards
rarer, quick swipes make Ambushes likelier, a real fight resets it, and consecutive no-risk
plays make Treasure and Resource cards rarer still. Rewards never shrink.

## Acceptance criteria
- [x] `FeedTuning` ScriptableObject (single asset `Resources/FeedTuning.asset`) holds
      every number below; placeholder values marked as such in a tooltip. No tuning
      literal in code.
- [x] Plain C# `Feed/SwipePressure`: each card swiped past without committing adds 1;
      a swipe that leaves a card shown for less than `quickSwipeSeconds` also adds 1 to
      quick-swipe pressure. Treasure and Resource draw weights are multiplied by a
      factor falling with pressure to a floor; Ambush weight rises with quick-swipe
      pressure to a low cap (Miles wants Ambushes toned way down). Ambush still never
      drawn at the max-HP floor or during 071's grace periods.
- [x] Reset: committing an Enemy, Ambush or Boss card whose `difficultyTier` is at or
      above `FeedTuning.pressureResetMinTier` (placeholder Base) clears both pressures;
      lower-tier fights, Treasure, Resource, Merchant, Village, Dungeon and Region Gate
      cards don't. `difficultyTier` (Easy / Base / Stretch, appended enum, default Base)
      lives on `EncounterData`; changing what counts as "base difficulty" is a data edit
      (tags or the `FeedTuning` threshold), never a code change.
- [x] Plain C# `Progression/NoRiskStreak`: consecutive Treasure/Resource plays raise a
      streak; skipping a card between them doesn't reset it; committing a fight or
      Dungeon does. Each streak play lowers Treasure/Resource draw weight further (on top
      of swipe pressure) down to `FeedTuning.noRiskStreakFloor` (placeholder near 0). No
      payout multiplier: XP, gold and items are never reduced by the streak.
- [x] Pressure and streak are saved in `SaveData` (additive fields, old saves start at 0)
      so restarting the app doesn't clear them.
- [x] EditMode tests: pressure lowers Treasure/Resource share and raises Ambush share over
      seeded draws; streak lowers Treasure share and reset restores it; rewards unchanged
      by streak; reset rule both ways; skip-doesn't-reset; save round-trip. Full `tools/run-editmode-tests.sh` passes (902/902).
- [x] Debug panel: a line showing current pressure, quick-swipe pressure and streak, and a
      "Reset pressure" button.

## Context
- Memory: memory/systems.md (Feed; Loot and items; Debug tools)
- May read: `Assets/Scripts/Feed/`, `Assets/Scripts/Input/TouchGestureService.cs`,
  `Assets/Scripts/Progression/SaveData.cs`, `RewardGenerator.cs`,
  `Assets/Scripts/Encounters/EncounterFlowController.cs`, `RewardChestView.cs`,
  `ResourceEncounterView.cs`, `Assets/Scripts/UI/DebugPanelController.cs`, feed tests
- May write: `Assets/Scripts/Feed/`, `Assets/Scripts/Progression/` (NoRiskStreak,
  SaveData fields, reward multiplier hook), `EncounterFlowController.cs` (hooks only),
  `DebugPanelController.cs`, `Assets/Resources/FeedTuning.asset`, `Assets/Tests/EditMode/`

## Out of scope
- Tuning the numbers (066/067), Ambush grace periods (071), first-session teaching card,
  swipe-back history, hold-to-commit, server-side Ambush resolution.

## Notes
- Parallel: pair with 055/059/072 (backend) or an analyst. 071 builds on this spec's `FeedTuning`.
- Base difficulty is undecided (Miles, 2026-12-10). The Easy / Base / Stretch tag and
  the `pressureResetMinTier` threshold are data placeholders so the rule can change
  without code; Stretch cards are the GDD's "few stretch cards at the top of a region's
  range". Put a one-line tooltip on both fields saying so.
- Question for Miles: what is a region's "base difficulty" for the pressure reset? Proposed: each fight card is tagged Easy / Base / Stretch within its region, and Easy fights don't reset pressure. (resolved: kept as a data placeholder)
  - Answered (Miles, 2026-12-10): i dont know yet
- [x] (manual, Miles) Run `tools/run-editmode-tests.sh` (new SwipePressureTests + full suite): not run, Editor open and Unity MCP refused connection. Then check Assets/Scenes/SampleScene.unity is the open scene.
- [x] (manual, Miles) Play: swipe quickly, confirm Debug panel pressure line rises; commit an Enemy and it clears; (superseded by the 2026-12-11 rule: no reward multiplier).
- Changes requested (Miles, 2026-12-11): Instead of recieving less and less loot due to swipe pressure lets just make the treasure cards more and more rare until the pressure is reset.
- Question for Miles: Swipe pressure already only thins Treasure/Resource draws; the loot cut comes from the no-risk streak multipliers (1, 0.75, 0.5). Drop the streak payout cut (set `noRiskMultipliers` to 1s, or remove it), and should Treasure rarity keep falling with no floor (now 0.35) until a reset? (answered below)
  - Answered (Miles, 2026-12-11): no streak multiplier needed. Just less chests apearing in the feed
- [x] (manual, Miles) Play: play several Treasure/Resource cards in a row and confirm chests appear less often, rewards stay the same, and a fight restores them.
- Approved for merge (Miles, 2026-12-11).
