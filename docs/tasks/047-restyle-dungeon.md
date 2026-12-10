# 047 — Hearth restyle: dungeon run screens

**Owner:** ui-stylist
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`), #encounter-types
**Depends on:** 043

## Goal
A dungeon run (the run screen, its room pages, rest and treasure rooms) uses the Hearth
kit, so dungeons look like the rest of the game.

## Acceptance criteria
- [ ] Restyled with the kit, reading `UiKit.Theme` (fonts via `StyleText`, panels/buttons/
      frames via the theme sprites, colours from tokens; HP bars use the `hp` / `danger`
      tokens): `Encounters/DungeonView.cs`, `Encounters/DungeonStepPageView.cs`.
- [ ] Neither file references `LegacyRuntime.ttf` or a hardcoded `Color` literal for UI
      chrome. The fight replay embedded in a fight room is `CombatPlaybackView` (046) and is
      not restyled here.
- [ ] Paging, room order, lock-on-loss/leave, layout order, elements and tap areas
      unchanged; body text and touch targets no smaller than today; text readable against
      Hearth surfaces.
- [ ] With Greybox active, these screens look as they do today.
- [ ] New colour needs follow 044's rule (one `UiKitTheme` field, default = today's value,
      set in Hearth and Greybox; listed in the report).
- [ ] EditMode test: neither file references `LegacyRuntime.ttf`. Full
      `tools/run-editmode-tests.sh` passes.
- [ ] (manual, Miles) Editor Game view, iPhone 9:16 and desktop browser size, Hearth: a
      dungeon card opened, paged through a Fight, a Rest and a Treasure room, and a run
      locked after leaving. Agent attaches Unity MCP screenshots if available. If a
      dungeon card isn't reliably in the feed, add a Debug panel button that puts one
      there (ui-engineer does that part if it needs new logic).

## Context
- Memory: memory/systems.md (UI kit, Encounters and dungeons sections),
  memory/ui-style.md (read only; source of truth for Hearth values)
- May read: the files listed above, `Assets/Scripts/UI/UiKit.cs`, `UiKitTheme.cs`,
  `UiKitElement.cs`, `Assets/Scripts/Feed/FeedCardView.cs` and
  `Assets/Scripts/Inventory/ProfileView.cs` (reference), `Assets/Scripts/Inventory/GearRowFactory.cs`
  (if treasure rows use it), `Assets/Scripts/UI/DebugPanelController.cs` (only if a setup
  button is needed), `Assets/UI/Kit/THEMES.md`, `Assets/Resources/UI/Themes/`,
  `.claude/rules/unity-conventions.md`
- May write: style code in the files listed above, `Assets/Scripts/UI/UiKitTheme.cs`
  (new tokens only), `Hearth.asset`, `Greybox.asset`, `Assets/Tests/EditMode/`

## Out of scope
- Dungeon generation, run state, room logic; combat playback (046); damage numbers (049).
- Resource encounter screen and message board (048); debug panel styling.
- New behaviour, animation, room art; writing `memory/ui-style.md`.

## Notes
- If 044–046 are building at the same time, add tokens after theirs merge so
  `UiKitTheme.cs` and the theme assets don't conflict.
- If a screen can't take the kit without a behaviour or layout change, stop and report it
  (ui-engineer takes that part).
- [ ] (manual, Miles) Unity MCP was unavailable, so no screenshots were taken; Editor check above still needed.
- Approved for merge (Miles, 2026-12-10).
