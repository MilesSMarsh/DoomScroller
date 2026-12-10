# 044 — Hearth restyle: Profile sub-views, gear rows, nav bar, connection-lost

**Owner:** ui-stylist
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`)
**Depends on:** 043

## Goal
Everything the player sees around the feed and inside Profile (top nav bar, equip slots,
gear/inventory rows, potions, attributes, the connection-lost screen) uses the Hearth kit
like the feed card and Profile already do.

## Acceptance criteria
- [ ] Restyled with the kit, reading `UiKit.Theme` (fonts via `StyleText`, panels/buttons/
      frames via the theme sprites and `StyleSliced`, colours from theme tokens):
      `UI/NavBarController.cs`, `Inventory/EquipSlotClusterView.cs`, `EquipSlotView.cs`,
      `EquipSlotDetailView.cs`, `PotionInventoryView.cs`, `AttributesPanelView.cs`,
      `Inventory/GearRowFactory.cs` (the inventory/gear rows Profile and later the shops
      use), `UI/ScrollAreaFactory.cs` if it sets colours, `UI/ConnectionLostView.cs`.
- [ ] None of these files references `LegacyRuntime.ttf` or a hardcoded `Color`
      literal for UI chrome; rarity tints in rows/slots come from the theme's rarity
      tokens (same values as today's `ItemRarityInfo`).
- [ ] Behaviour, layout order, elements and tap areas unchanged; body text no smaller
      and touch targets no smaller than today; text readable against Hearth surfaces.
- [ ] With Greybox active, these screens look as they do today.
- [ ] If a needed colour has no token, add one field to `UiKitTheme` with a default equal
      to today's value and set it in Hearth and Greybox; list added tokens in the report.
- [ ] EditMode test: none of the files above references `LegacyRuntime.ttf`; and, where a
      view can be built headless (e.g. `GearRowFactory`, `ConnectionLostView`), its
      `Text` uses the active theme's font. Full `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Editor Game view, iPhone 9:16 and desktop browser size, Hearth:
      nav bar, Profile with equip slot detail open, Potions tab, Attributes, and the
      connection-lost screen (stop the local server while logged in). Agent attaches a
      Unity MCP screenshot per screen if available.

## Context
- Memory: memory/systems.md (UI kit section), memory/ui-style.md (read only)
- May read: the files listed above, `Assets/Scripts/UI/UiKit.cs`, `UiKitTheme.cs`,
  `UiKitElement.cs`, `Assets/Scripts/Inventory/ProfileView.cs` and
  `Assets/Scripts/Feed/FeedCardView.cs` (reference for how 042 applied the kit),
  `Assets/Scripts/Inventory/ItemRarityInfo.cs`, `Assets/UI/Kit/THEMES.md`,
  `Assets/Resources/UI/Themes/`, `.claude/rules/unity-conventions.md`
- May write: style code in the files listed above, `Assets/Scripts/UI/UiKitTheme.cs`
  (new tokens only), `Assets/Resources/UI/Themes/Hearth.asset` and `Greybox.asset`,
  `Assets/Tests/EditMode/` (new restyle tests)

## Out of scope
- Village, shops, Wandering Merchant (045); combat and reward screens (046).
- Debug panel (dev-only), dungeon / resource encounter screens, message board.
- New behaviour, animation, icons or illustrated art; writing `memory/ui-style.md`.

## Notes
- Hearth values are in `Assets/UI/Kit/THEMES.md` and `Hearth.asset`; `memory/ui-style.md`
  is still unwritten, so the theme asset is the source of truth until Miles fills it in.
- If a screen can't take the kit without a behaviour or layout change, stop and report it
  (ui-engineer takes that part) rather than changing behaviour.
- `ProfileController.cs` has uncommitted account work in the tree; it's not in this
  spec's write set.
- Question for Miles: Rarity colours differ between `ItemRarityInfo` and the theme/ui-style.md palette. Hearth uses the ui-style.md values (Greybox.asset is set to the `ItemRarityInfo` values), so `Hearth_RarityTokens_MatchItemRarityInfo` fails against the acceptance criterion. Keep ui-style.md (then the criterion and test change) or copy `ItemRarityInfo` into Hearth (then ui-style.md changes)? (answered below)
  - Answered (Miles, 2026-12-10): update the colors using the ui theme
- Question for Miles: ui-style.md reads "HP / reward #C6E58B" but `Hearth.asset` has HP #FF9C8A. The nav bar shows full HP in the text colour and low HP in #FF9C8A. Should HP be green? (answered below)
  - Answered (Miles, 2026-12-10): hp should be red
- Approved for merge (Miles, 2026-12-10).
