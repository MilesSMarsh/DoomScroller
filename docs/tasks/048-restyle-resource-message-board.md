# 048 — Hearth restyle: resource encounter screen and message board

**Owner:** ui-stylist
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`), #encounter-types
**Depends on:** 043

## Goal
The resource-node minigame screen and the message board (shown in the Tavern) use the
Hearth kit, so no encounter screen is left in greybox.

## Acceptance criteria
- [ ] Restyled with the kit, reading `UiKit.Theme` (fonts via `StyleText`, panels/buttons/
      frames via the theme sprites, colours from tokens): `Encounters/ResourceEncounterView.cs`
      (timer, reward-threshold rows, result) and `Social/MessageBoardView.cs` (board panel,
      message rows, author/name labels).
- [ ] Neither file references `LegacyRuntime.ttf` or a hardcoded `Color` literal for UI
      chrome. The replay inside the resource fight is `CombatPlaybackView` (046) and is
      not restyled here.
- [ ] Timer, thresholds, rewards, message content, layout order, elements and tap areas
      unchanged; body text and touch targets no smaller than today; text readable against
      Hearth surfaces.
- [ ] With Greybox active, these screens look as they do today.
- [ ] New colour needs follow 044's rule (one `UiKitTheme` field, default = today's value,
      set in Hearth and Greybox; listed in the report).
- [ ] EditMode test: neither file references `LegacyRuntime.ttf`; `MessageBoardView.Create`
      built headless uses the active theme's font. Full `tools/run-editmode-tests.sh` passes.
- [ ] (manual, Miles) Editor Game view, iPhone 9:16 and desktop browser size, Hearth: a
      resource card played through to its reward, and the Tavern with its message board.
      Agent attaches Unity MCP screenshots if available. If a resource card isn't
      reliably in the feed, add a Debug panel button that puts one there (ui-engineer
      does that part if it needs new logic).

## Context
- Memory: memory/systems.md (UI kit, Encounters and dungeons, Social sections),
  memory/ui-style.md (read only; source of truth for Hearth values)
- May read: the files listed above, `Assets/Scripts/Encounters/VillageTavernView.cs`
  (how the board is hosted; read only), `Assets/Scripts/UI/UiKit.cs`, `UiKitTheme.cs`,
  `UiKitElement.cs`, `Assets/Scripts/UI/ScrollAreaFactory.cs`,
  `Assets/Scripts/Feed/FeedCardView.cs` (reference), `Assets/Scripts/UI/DebugPanelController.cs`
  (only if a setup button is needed), `Assets/UI/Kit/THEMES.md`,
  `Assets/Resources/UI/Themes/`, `.claude/rules/unity-conventions.md`
- May write: style code in the files listed above, `Assets/Scripts/UI/UiKitTheme.cs`
  (new tokens only), `Hearth.asset`, `Greybox.asset`, `Assets/Tests/EditMode/`

## Out of scope
- Resource minigame rules, reward thresholds; combat playback (046); damage numbers (049).
- Message content and the GDD's real player chat (canned chatter stays as-is);
  Tavern view chrome (045); dungeon screens (047); debug panel styling.
- New behaviour, animation, art; writing `memory/ui-style.md`.

## Notes
- The message board's only caller is the Tavern (`VillageTavernView`), restyled in 045;
  the board inside it stays greybox until this spec merges.
- If 044–046 are building at the same time, add tokens after theirs merge so
  `UiKitTheme.cs` and the theme assets don't conflict.
- If a screen can't take the kit without a behaviour or layout change, stop and report it
  (ui-engineer takes that part).
- [ ] (manual, Miles) Hearth and Greybox look in the Editor; no screenshots (Unity MCP unavailable). Minor Greybox drift: resource background and Post button/placeholder use the nearest existing tokens (combatBackground, primary, placeholderText), differing by under 0.05 alpha/channel.
- Approved for merge (Miles, 2026-12-10).
