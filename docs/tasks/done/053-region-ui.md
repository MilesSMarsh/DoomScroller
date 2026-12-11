# 053 — Crossroads: region travel from the Village

**Owner:** ui-engineer
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#feed-generation (Regions, return trips), #encounter-types (Village)
**Depends on:** 051, 052, 060, 074

## Goal
Once the player has beaten the Green Valley boss (which unlocks the Forest), the Village
gains a Crossroads section where they see every region and travel to any unlocked one. There is no region button on the feed.

## Acceptance criteria
- [ ] The feed region header and its travel sheet are gone: `RegionHeaderView.cs` (+ meta)
      deleted and its `RegionHeaderView.Create` line removed from `FeedController.Start`.
      `FeedController`'s region rebuild on `RegionProgress.Changed` stays.
- [ ] New Village section "Crossroads" (`Encounters/VillageCrossroadsView.cs`, registered in
      `VillageView.Establishments`, last in the strip). It is shown only once the player
      has beaten the Green Valley boss (`BossProgress.TimesDefeated` of the order-1
      region's `boss` >= 1); before that it is hidden completely (not in the swipe strip
      or its labels).
      Visibility is re-checked on every `VillageView.Show`.
- [ ] Crossroads lists region assets in `order`: current (marked "You are here", no
      button), unlocked (Travel button), locked (name and "Beat the previous region's boss
      to unlock"; no button; 061 names the boss). Regions with no asset (e.g. the Desert) are not listed.
- [ ] Travel calls `RegionProgress.TravelTo`, closes the Village and returns to the feed,
      which shows only the new region's cards (existing `FeedController.RebuildForRegion`).
- [ ] Rows come from the existing `UI/RegionSheetModel` (keep or rename to
      `CrossroadsModel`; drop the header text and close-swipe members it no longer needs),
      plus the unlock rule above. Keep the `ExtraText` hook for 061's per-region boss/gate
      line.
- [ ] Built from the Doom Scroller kit (`UiKit.Theme`, `StyleText`/`StyleButton`, kit
      prefabs) like the other Village sections, existing tokens only; no
      `LegacyRuntime.ttf` or `Color` literals. New token needs go in the report for 062.
- [ ] EditMode tests (adapt `RegionSheetModelTests`): order, current/unlocked/locked
      states, locked label, travel call, hidden before the Green Valley boss win,
      shown after it, not shown by a win against another region's boss alone. Full `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Editor Game view, iPhone 9:16 and desktop browser size, Hearth: new
      save, open the Village, no Crossroads section and no region button on the feed;
      Debug "Defeat boss (open gate)" in Green Valley, reopen the Village, Crossroads is
      there with the Forest unlocked (074); travel to the Forest, feed shows only Forest cards; open the
      Village again and travel back. Agent attaches Unity MCP screenshots if available.

## Context
- Memory: memory/systems.md (Feed; Village and shops; UI kit), memory/ui-style.md (read only)
- May read: `Assets/Scripts/UI/RegionSheetModel.cs`, `RegionHeaderView.cs` (to reuse row
  layout before deleting), `Assets/Tests/EditMode/RegionSheetModelTests.cs`,
  `Assets/Scripts/Encounters/VillageView.cs`, `VillageInnView.cs` (reference section),
  `EncounterFlowController.cs`, `Assets/Scripts/Feed/FeedController.cs`,
  `RegionDefinition.cs`, `Assets/Scripts/Progression/RegionProgress.cs`, `BossProgress.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Scripts/UI/UiKit.cs`,
  `UiKitTheme.cs`, `UiKitElement.cs`, `Assets/UI/Kit/THEMES.md`
- May write: `Assets/Scripts/UI/RegionSheetModel.cs` (or its rename), delete
  `RegionHeaderView.cs`, new `Assets/Scripts/Encounters/VillageCrossroadsView.cs`,
  `VillageView.cs`, `EncounterFlowController.cs` (pass region/boss progress, close on
  travel), `FeedController.cs` (remove the header line), `Assets/Tests/EditMode/`

## Out of scope
- New tokens and polish (062), boss/gate status per region row (061), the Region Gate
  card (061), map art, travel animation, progressive unlock of the other Village
  buildings.

## Notes
- Replaces the earlier header-button + travel-sheet build (rejected by Miles, never
  committed). `RegionSheetModel` and its tests are reused; `RegionHeaderView` is removed.
- The Village (Tavern card) is in both Green Valley and Forest card lists, so the
  Crossroads is reachable from every region.
- Parallel: pair with 072 (backend) or an analyst; not with another Unity agent.
- Question for Miles: does "beat the first boss" mean the first win against the Green Valley boss specifically, or the first win against any region boss (same thing today, differs if a later region's boss is ever reachable first)?
  - Answered (Miles, 2026-12-11): the Green Valley boss specifically.
- Question for Miles: after the first Green Valley boss win the Forest is still locked until the player enters the gate, so the Crossroads would only show Green Valley (current) and a locked Forest; show it then anyway, or only once a second region is unlocked?
  - Answered (Miles, 2026-12-11): beating the boss unlocks the next region, not the gate; the gate is a quick-travel card added after the first win (073/074). So the Forest is unlocked when the Crossroads appears.
- Question for Miles: before it unlocks, should the Crossroads be hidden entirely (spec default) or shown as a locked section with a "Beat a region boss to open the Crossroads" teaser?
  - Answered (Miles, 2026-12-11): hidden completely.
- Approved for merge (Miles, 2026-12-11).
- [ ] (manual, Miles) Village swipe strip with Crossroads shown and hidden (labels, last page, no blank page); Crossroads rows fit at iPhone 9:16 and desktop size.
- Tokens for 062: none new; Crossroads reuses card/rowSurface/rowLocked/captionText/statusText/subtitleText.
