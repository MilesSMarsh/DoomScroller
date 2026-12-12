# 071 — Ambush grace periods: new accounts and each app open

**Owner:** gameplay-engineer
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#feed-generation (Ambush), #first-session
**Depends on:** 054

## Goal
New players get used to the game before any Ambush: no Ambush in an account's first 30
cards, and none in the first 10 cards each time the game is opened, without letting a
player dodge Ambushes by closing and reopening the app.

## Acceptance criteria
- [x] `FeedTuning` fields (placeholders, tooltips say so): `newAccountAmbushGraceCards`
      (30), `sessionAmbushGraceCards` (10), `sessionGraceResetMinutes` (60).
- [x] Plain C# `Feed/AmbushGrace` (no Unity types): counts cards shown in the feed
      (Landing excluded) as `lifetimeCardsShown` and `sessionCardsShown`. On app open /
      profile load, if server time minus `sessionGraceStartedUtc` is at least
      `sessionGraceResetMinutes`, the session restarts (`sessionCardsShown` = 0,
      start = now); otherwise the saved session continues, so reopening the app within
      the hour gives no fresh grace.
- [x] While `lifetimeCardsShown` < 30 or `sessionCardsShown` < 10, the feed draws no
      Ambush (added to `FeedDrawRules` next to the max-HP floor rule; the type is skipped,
      not replaced by a forced card).
- [x] Time comes from the server offset already used by `PlayerHealth.SetServerTime`
      (device clock changes nothing); offline build uses device UTC.
- [x] The three fields are saved in `SaveData` (additive; old saves load with
      `lifetimeCardsShown` = 30, so existing players aren't given a new-account grace, and
      a session that starts on first load).
- [x] Debug panel line shows both counters and minutes until the session grace can reset.
- [x] EditMode tests: no Ambush drawn in the first 30 lifetime / 10 session cards over
      seeded draws, Ambushes possible after; reopen at 59 min continues, at 60 min
      restarts; old-save default; save round-trip. Full `tools/run-editmode-tests.sh`
      passes.

## Context
- Memory: memory/systems.md (Feed; Health, loss and regen; Save and persistence; Debug tools)
- May read: `Assets/Scripts/Feed/` (FeedDrawRules, RegionFeedDrawer, FeedController,
  FeedTuning), `Assets/Scripts/Progression/SaveData.cs`, `PlayerHealth.cs` (server time
  only), `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Scripts/UI/DebugPanelController.cs`,
  feed tests
- May write: `Assets/Scripts/Feed/`, `SaveData.cs` (fields), `ProfileController.cs`
  (wire-up only), `DebugPanelController.cs`, `Assets/Resources/FeedTuning.asset`,
  `Assets/Tests/EditMode/`

## Out of scope
- Server guard on the counters (072), server-side Ambush resolution, tuning (066/067),
  the hand-picked first-session cards.

## Notes
- Parallel: pair with 072 (backend) or an analyst.
- Counter location: the counters live in the save the client uploads; an account-lifetime
  count kept only on the device could be reset by editing the save, so 072 makes the
  server refuse any upload that lowers them. Ambushes still resolve on the device, so
  this stops save edits, not a modified client.
- From 072: send `sessionGraceStartedUtc` as UTC ticks (long), like `healthLastRegenUtcTicks`; server option `SESSION_GRACE_RESET_MINUTES` (default 60).
- [x] (manual, Miles) Debug panel grace line shows lifetime/session counts and minutes to reset; no Ambush in a fresh account's first 30 cards.
- Approved for merge (Miles, 2026-12-11).
