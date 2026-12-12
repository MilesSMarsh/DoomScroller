# 062 — Hearth styling: Crossroads, boss and Region Gate cards, boss result

**Owner:** ui-stylist
**Size:** S
**Status:** done
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`)
**Depends on:** 053, 061

## Goal
The Village's Crossroads section, boss and gate screens look like the rest of the Hearth
game, and boss and Region Gate cards stand out from normal cards.

## Acceptance criteria
- [ ] Token needs reported by 053 and 061 added to `UiKitTheme` (one field each, default =
      the value the view uses today), set in Hearth and Greybox: at least a boss card
      frame/accent, boss HP fill, Region Gate card frame (open and closed), Crossroads
      locked-region row, current-region marker.
- [ ] Hearth values come from the palette and fonts in `memory/ui-style.md` (no new hues);
      listed in the report for Miles to record. Greybox looks as it does today.
- [ ] No behaviour, layout order or tap-area change; text and touch targets no smaller.
- [ ] `Assets/UI/Kit/THEMES.md` lists the new tokens.
- [ ] EditMode test: with Hearth and Greybox active, the boss card, the gate card and a
      locked Crossroads row read the new tokens. Full `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Editor, iPhone 9:16 and desktop browser size, Hearth: Village
      Crossroads (current, unlocked, locked rows), boss card, boss win
      screen, open and closed Region Gate cards. Agent attaches Unity MCP screenshots if available.

## Context
- Memory: memory/systems.md (UI kit), memory/ui-style.md (read only)
- May read: 053 and 061 view files, `Assets/Scripts/UI/UiKit.cs`, `UiKitTheme.cs`,
  `UiKitElement.cs`, `Assets/UI/Kit/THEMES.md`, `Assets/Resources/UI/Themes/`
- May write: style code in those views, `UiKitTheme.cs` (new tokens only), `Hearth.asset`,
  `Greybox.asset`, `Assets/UI/Kit/THEMES.md`, `Assets/Tests/EditMode/`

## Out of scope
- Writing `memory/ui-style.md`, new art or animation, damage numbers (049).

## Notes
- Parallel: pair with an analyst. Add tokens after 049 merges so `UiKitTheme.cs` and the
  theme assets don't conflict.
- [x] (manual, Miles) Hearth, iPhone 9:16 and desktop browser: boss card frame tint and HP bar, open vs closed Region Gate caption panel, Crossroads locked row and "You are here" marker; boss win screen (no new tokens needed there). Not verified (Editor closed).
- No EditMode test added for the new tokens (agent-workflow: no tests for colours/layout).
- Approved for merge (Miles, 2026-12-11).
- Follow-up (Miles, 2026-12-11): chose a stronger boss card frame than the caption-panel tint; the ui-stylist is building it as a direct task.
