# 043 — Remove the unused Moonlit and Wildwood UI themes

**Owner:** ui-stylist
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`)
**Depends on:** 042 (done)

## Goal
Only the picked Hearth theme and the Greybox fallback ship, so later restyles only have to
keep two themes working.

## Acceptance criteria
- [ ] `Assets/Resources/UI/Themes/` holds only `Hearth.asset` and `Greybox.asset` (+ `.meta`);
      `Moonlit.asset` and `Wildwood.asset` and their `.meta` files are deleted.
- [ ] The sprite sets only those themes used (`Assets/UI/Kit/Sprites/Rounded/` and
      `Carved/`, + `.meta`) are deleted; `Chamfer/` (Hearth) and `Square/` (Greybox) stay.
- [ ] `UiKitGenerator.cs`: menu Doom Scroller > UI Kit > Regenerate no longer creates the
      Moonlit/Wildwood themes or the Rounded/Carved sprite sets (their `Shape` values and
      shape-only code paths removed); Hearth and Greybox output is unchanged.
- [ ] `UiKit.asset` still has Hearth as Active Theme; no scene, prefab or asset references
      the deleted GUIDs.
- [ ] Tests updated: `UiKitLookAcceptanceTests` sprite-set list is Chamfer + Square, and
      the variant test checks Hearth vs Greybox (distinct background and primary) instead
      of the three trial themes. `UiKitTests` and `UiKitPrefabApplyTests` still pass.
- [ ] `Assets/UI/Kit/THEMES.md` describes Hearth (active) and Greybox only: switching steps,
      regenerate steps, Hearth's values; the Moonlit/Wildwood columns are gone.
- [ ] Full `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Press Play: feed card, Profile and account screen look as before
      with Hearth.

## Context
- Memory: memory/systems.md (UI kit section)
- May read: `Assets/UI/Kit/` (incl. `THEMES.md`, `Editor/UiKitGenerator.cs`),
  `Assets/Resources/UI/`, `Assets/Scripts/UI/UiKit.cs`, `Assets/Scripts/UI/UiKitTheme.cs`,
  `Assets/Tests/EditMode/UiKitTests.cs`, `UiKitLookAcceptanceTests.cs`, `UiKitPrefabApplyTests.cs`
- May write: `Assets/Resources/UI/Themes/` (deletions only), `Assets/UI/Kit/Sprites/`
  (deletions only), `Assets/UI/Kit/Editor/UiKitGenerator.cs`, `Assets/UI/Kit/THEMES.md`,
  the three `UiKit*Tests.cs` files

## Out of scope
- Changing any Hearth or Greybox value, restyling screens (044–046), writing
  `memory/ui-style.md` (Miles owns it).
- `docs/screenshots/042/` stays as the record of the trial.

## Notes
- Run before 044–046 so new theme tokens only need adding to two themes; it touches the
  same tests, so don't run it alongside them.
- Approved for merge (Miles, 2026-12-10).
