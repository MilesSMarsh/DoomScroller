# 042 — Build the in-house Doom Scroller UI kit and apply it to feed card, Profile and account screen

**Owner:** ui-stylist
**Size:** L
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`), #executive-summary (tone)
**Depends on:** 040 (the account screen must exist to be styled)

## Goal
Doom Scroller has its own small UI kit (no third-party kit), and the feed card, the
Profile screen and the account screen use it, with 2–3 colour/shape variants Miles can
switch between in Unity to pick the look.

## Acceptance criteria
- [ ] Kit lives under `Assets/UI/Kit/` (`Sprites/`, `Fonts/`, `Prefabs/`), every file with a
      `.meta`. Sprites, all 9-sliced (borders set in the importer, Sprite mode Single,
      no mipmaps, sized for crisp scaling at 9:16 phone and desktop browser): panel,
      card, button (normal / pressed / disabled, plus a selected/highlight state),
      input field, toggle (on / off), divider, icon frame. Made procedurally (an Editor
      menu command under `Assets/UI/Kit/Editor/` that writes the PNGs, so shape variants
      regenerate) or as simple hand-made PNGs. PNG is already LFS in `.gitattributes`;
      check any other new binary type first.
- [ ] One font family (title + body; a second display face only if it clearly helps)
      under an OFL or equally free licence allowing commercial iOS + web use and storage
      in a private repo; its licence file sits next to it in `Fonts/`. Usable by the
      legacy UGUI `Text` the views use today and, if 040 uses `TMP_InputField`, a TMP font
      asset for it. `.ttf`/`.otf` are already LFS. Downloaded font archives are untrusted:
      unpack in an empty folder outside `Assets/`, copy in only the font and licence.
- [ ] Colour tokens and look values in a `UiKitTheme` ScriptableObject (`DoomScroller.UI`;
      background, surface, primary, accent, text, muted text, danger, rarity colours
      Common…Legendary, HP, plus font sizes, corner/padding values and which sprite set).
      A `UiKit` asset at `Assets/Resources/UI/UiKit.asset` holds the prefab references and
      one active-theme field the views read at runtime.
- [ ] Prefabs in `Assets/UI/Kit/Prefabs/`: Button, Panel, Card, InputField, Header, each
      taking its colours/sprites/fonts from the active theme. No third-party scripts,
      DLLs or editor tools.
- [ ] Applied to `Feed/FeedCardView.cs`, `Inventory/ProfileView.cs` and the 040 account
      screen view: colours, fonts and sprites come from the kit/theme instead of
      hardcoded values or `LegacyRuntime.ttf`; nothing about behaviour, layout order,
      elements or tap areas changes. No other screens are restyled.
- [ ] Variants: 2–3 `UiKitTheme` assets (e.g. different palette and corner/border shape),
      plus a `Greybox` theme reproducing today's look. Switching is one field change on
      `UiKit.asset` (documented in the report). If shape variants need separate sprite
      sets and that gets expensive, ship colour-only variants and say so.
- [ ] Text stays readable (contrast; body text no smaller than today's) and touch targets
      no smaller than today's in every variant.
- [ ] Full `tools/run-editmode-tests.sh` passes (add a test that `UiKit.asset` loads and
      every theme has its sprites and font assigned).
- [x] (manual, Miles) In the Editor, Game view at an iPhone 9:16 size and a desktop
      browser window: switch through each theme on the feed, Profile and account screen
      and pick one. If Unity MCP is available, the agent attaches a screenshot per theme
      per screen to the report; otherwise Miles takes them.
- [x] (manual, Miles) One `tools/build-webgl.sh --development` build with the leading
      theme active: fonts and sprites render in the browser.

## Context
- Memory: memory/ui-style.md (this task feeds it), memory/narrative.md (read only, for tone)
- May read: `Assets/Scripts/Feed/FeedCardView.cs`, `Assets/Scripts/Inventory/ProfileView.cs`,
  the 040 account screen view + model in `Assets/Scripts/UI/`, `Assets/Scripts/UI/`
  (shared helpers), `.gitattributes`, `.claude/rules/unity-conventions.md`
- May write: `Assets/UI/Kit/`, new `Assets/Scripts/UI/UiKit.cs` / `UiKitTheme.cs` (+ `.meta`),
  `Assets/Resources/UI/`, style values in `FeedCardView.cs`, `ProfileView.cs` and the 040
  account screen view, `Assets/Tests/EditMode/`, `.gitattributes` (only to add LFS for a
  new binary type)

## Out of scope
- Writing `memory/ui-style.md` (Miles owns it; the report drafts its Palette / Fonts /
  Spacing / Cards / Buttons entries for each theme so Miles can paste the winner's).
- Restyling other screens (nav bar, inventory, shops, connection-lost, debug panel) —
  follow-up specs after the pick; removing the losing themes.
- New UI behaviour, an in-game theme switcher, animation, final illustrated art.

## Notes
- Decided (Miles, 2026-12-06): no third-party UI kit; we make our own. The kit replaces
  the old plan of trialling downloaded kits.
- Views build their UI at runtime in code, so they instantiate kit prefabs / read the
  theme through `UiKit` (loaded from `Resources`), not via scene edits.
- If a screen can't take the kit without a behaviour or layout change, stop and report
  it rather than changing behaviour (ui-engineer would take that part).
- If the work outgrows one session, finish the kit + feed card + Profile first and
  report; the producer splits the account screen into a follow-up.
- After Miles picks: he records the theme in `memory/ui-style.md`; the producer writes
  the follow-ups (restyle remaining screens, drop unused themes).
- Screenshots: 24 taken via Unity MCP (4 themes × feed/Profile/account × 1080×1920 phone and 1920×1080 desktop) in `docs/screenshots/042/`, shown on the dashboard. Feed shots were taken logged in to the local dev server; each theme shows a different random card.
- Question for Miles: Equip slots, potions and attributes inside Profile are separate views and still greybox; include them in the restyle follow-up? (answered below)
  - Answered (Miles, 2026-12-09): yes
- Manual check passed (Miles, 2026-12-09): I like the hearth theme
- Manual check passed (Miles, 2026-12-09): hearth theme
- Approved for merge (Miles, 2026-12-09). hearth theme
