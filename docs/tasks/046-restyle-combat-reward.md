# 046 — Hearth restyle: combat playback, combat resolution and reward chest

**Owner:** ui-stylist
**Size:** M
**Status:** todo
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`), #combat
**Depends on:** 044; the uncommitted account-guard change in `CombatResolutionView.cs`
(041 work) merged first

## Goal
The fight replay, the fight result and the reward chest use the Hearth kit, so the core
loop (card → fight → reward) looks consistent end to end.

## Acceptance criteria
- [ ] Restyled with the kit, reading `UiKit.Theme` (panels, buttons, HP bars, labels,
      result banner and reward rows): `Combat/CombatPlaybackView.cs`,
      `Encounters/CombatResolutionView.cs`, `Encounters/RewardChestView.cs`. HP bars use
      the `hp` / `danger` tokens; reward rows reuse `GearRowFactory` where they already do.
- [ ] None of these files references `LegacyRuntime.ttf` for chrome text; no hardcoded
      `Color` literal for UI chrome. Damage numbers and status-effect pop-ups keep
      today's font, size, colours and animation (see Out of scope).
- [ ] Replay timing, beat order, result logic, layout order, elements and tap areas
      unchanged; body text and touch targets no smaller than today.
- [ ] With Greybox active, these screens look as they do today.
- [ ] New colour needs follow 044's rule (one `UiKitTheme` field, default = today's value,
      set in Hearth and Greybox; listed in the report).
- [ ] EditMode test: chrome text in these files uses the theme font (source scan allowing
      only the damage-number code to keep the legacy font, or a headless build of the
      view). Existing combat/replay tests still pass; full `tools/run-editmode-tests.sh` passes.
- [ ] (manual, Miles) Editor Game view, iPhone 9:16 and desktop browser size, Hearth: one
      won fight and one lost fight from a feed card through replay, result and reward
      chest. Agent attaches Unity MCP screenshots if available. (A loss can be set up
      with the existing Debug panel "Borderline Odds HP" button.)

## Context
- Memory: memory/systems.md (UI kit, Combat sections), memory/ui-style.md (read only)
- May read: the files listed above, `Assets/Scripts/Inventory/GearRowFactory.cs`,
  `Assets/Scripts/UI/UiKit.cs`, `UiKitTheme.cs`, `UiKitElement.cs`,
  `Assets/Scripts/Feed/FeedCardView.cs` (reference), `Assets/UI/Kit/THEMES.md`,
  `Assets/Resources/UI/Themes/`, combat-view tests in `Assets/Tests/EditMode/`,
  `.claude/rules/unity-conventions.md`
- May write: style code in the files listed above, `Assets/Scripts/UI/UiKitTheme.cs`
  (new tokens only), `Hearth.asset`, `Greybox.asset`, `Assets/Tests/EditMode/`

## Out of scope
- Damage numbers: the kit has no damage-number style (`THEMES.md`: "not covered").
- Hold-to-commit: the kit has no style for it, and it isn't built (cards commit on tap,
  see `EncounterFlowController`).
- Dungeon and resource encounter screens, message board, debug panel.
- Combat logic, replay timing, new animation or VFX; writing `memory/ui-style.md`.

## Notes
- If a screen can't take the kit without a behaviour or layout change, stop and report it
  (ui-engineer takes that part).
- Question for Miles: Should the dungeon screens (`DungeonView`, `DungeonStepPageView`), the resource encounter screen and the message board get a Hearth restyle spec too? They weren't in the restyle list and stay greybox after 044–046. (answered below)
  - Answered (Miles, 2026-12-10): yes they should
- Question for Miles: Do you want damage numbers and hold-to-commit added to the kit (new theme tokens, and building hold-to-commit per GDD "Second to second") as a later spec, or leave them as they are? (answered below)
  - Answered (Miles, 2026-12-10): yes
