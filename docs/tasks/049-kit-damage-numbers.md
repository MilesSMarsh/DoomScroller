# 049 — Kit damage-number styles, applied in combat playback

**Owner:** ui-stylist
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`), #combat
**Depends on:** 043, 046

## Goal
Damage numbers and status pop-ups in the fight replay (hits, misses, damage-over-time
ticks, "REVIVED!") use the theme's font and colours, so the replay matches the rest of
the Hearth game.

## Acceptance criteria
- [ ] `UiKitTheme` gains damage-number tokens: a font, sizes for hit / miss / DoT tick /
      status pop-up, and colours for player hit, enemy hit, miss, DoT tick and status
      pop-up. Greybox values equal today's (`CombatPlaybackView`: sizes 50 / 36 / 32 / 44,
      colours white, (1, 0.35, 0.3), white at 0.7 alpha, `DotTickColor`, (0.4, 0.9, 1),
      `LegacyRuntime.ttf`), so Greybox looks unchanged.
- [ ] Hearth values are drawn from the Hearth palette and fonts in `memory/ui-style.md`
      (no new hues); listed in the report for Miles to record in `memory/ui-style.md`.
      Sizes no smaller than today's.
- [ ] `Combat/CombatPlaybackView.cs` `SpawnPopup` callers read these tokens; no
      `LegacyRuntime.ttf` or `Color` literal is left in the pop-up code.
- [ ] Pop-up timing, rise, beat order and which beat shows which pop-up unchanged.
- [ ] `Assets/UI/Kit/THEMES.md` no longer says damage numbers are "not covered" and
      lists the new tokens.
- [ ] EditMode test: with each of Hearth and Greybox active, a pop-up of each kind built
      by the playback view uses the theme's font, size and colour for that kind.
      Existing combat/replay tests pass; full `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Editor Game view, iPhone 9:16, Hearth: one feed fight replayed,
      showing player and enemy hit numbers and a MISS. DoT and REVIVED! styles are covered
      by the EditMode test. Agent attaches Unity MCP screenshots if available.

## Context
- Memory: memory/systems.md (UI kit, Combat sections), memory/ui-style.md (read only;
  source of truth for Hearth values)
- May read: `Assets/Scripts/Combat/CombatPlaybackView.cs`, `Assets/Scripts/UI/UiKit.cs`,
  `UiKitTheme.cs`, `UiKitElement.cs`, `Assets/UI/Kit/THEMES.md`,
  `Assets/Resources/UI/Themes/`, combat-view tests in `Assets/Tests/EditMode/`,
  `.claude/rules/unity-conventions.md`
- May write: pop-up style code in `CombatPlaybackView.cs`, `Assets/Scripts/UI/UiKitTheme.cs`
  (new tokens only), `Hearth.asset`, `Greybox.asset`, `Assets/UI/Kit/THEMES.md`,
  `Assets/Tests/EditMode/`

## Out of scope
- Hold-to-commit: not built (cards commit on a tap) and Should scope; its progress style
  gets designed when hold-to-commit is specced.
- New pop-up animation, VFX, crit styling or new pop-up kinds; combat logic and replay
  timing; the rest of the combat chrome (046); writing `memory/ui-style.md`.

## Notes
- If 047/048 are building at the same time, add tokens after theirs merge so
  `UiKitTheme.cs` and the theme assets don't conflict.
- [ ] (manual, Miles) Hearth pop-up look not screenshotted (Unity MCP unavailable); widened pop-up box 220 to 300 so "REVIVED!" does not wrap in Noto Sans Bold.
- Approved for merge (Miles, 2026-12-10).
