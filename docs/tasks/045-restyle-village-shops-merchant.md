# 045 — Hearth restyle: Village, its buildings and shops, Wandering Merchant

**Owner:** ui-stylist
**Size:** L
**Status:** approved
**GDD:** docs/gdd/GDD.md#memory-and-context (`memory/ui-style.md`), #encounter-types
**Depends on:** 044 (shared gear rows and any new tokens)

## Goal
The Village hub, every building in it and the Wandering Merchant use the Hearth kit, so
shopping and crafting look like the rest of the game.

## Acceptance criteria
- [ ] Restyled with the kit, reading `UiKit.Theme` (fonts via `StyleText`, panels/
      buttons/frames via theme sprites, colours from tokens; buy/sell/craft/upgrade
      buttons use the kit button states incl. disabled when unaffordable):
      `Encounters/VillageView.cs`, `VillageMarketView.cs`, `VillageBlacksmithView.cs`,
      `VillageAlchemistView.cs`, `VillageInnView.cs`, `VillageTavernView.cs`,
      `VillageQuestBoardView.cs`, `WanderingMerchantView.cs`.
- [ ] None of these files references `LegacyRuntime.ttf` or a hardcoded `Color`
      literal for UI chrome; item rows reuse the 044-restyled `GearRowFactory`.
- [ ] Behaviour, prices, layout order, elements and tap areas unchanged; body text and
      touch targets no smaller than today; text readable against Hearth surfaces.
- [ ] With Greybox active, these screens look as they do today.
- [ ] New colour needs follow 044's rule (one `UiKitTheme` field, default = today's value,
      set in Hearth and Greybox; listed in the report).
- [ ] EditMode test: none of the files above references `LegacyRuntime.ttf`. Full
      `tools/run-editmode-tests.sh` passes.
- [ ] (manual, Miles) Editor Game view, iPhone 9:16 and desktop browser size, Hearth:
      Village hub, Market, Blacksmith (craft + upgrade), Alchemist, Inn, Tavern, Quest
      Board, and a Wandering Merchant card opened, including an unaffordable item. Agent
      attaches Unity MCP screenshots if available. If reaching the Village or Merchant
      needs setup, add a Debug panel button that puts one in the feed (or grants gold) —
      ui-engineer does that part if it needs new logic.

## Context
- Memory: memory/systems.md (UI kit, Village/shops sections), memory/ui-style.md (read only)
- May read: the files listed above, `Assets/Scripts/Inventory/GearRowFactory.cs`,
  `Assets/Scripts/UI/UiKit.cs`, `UiKitTheme.cs`, `UiKitElement.cs`,
  `Assets/Scripts/UI/ScrollAreaFactory.cs`, `Assets/Scripts/Inventory/ProfileView.cs`
  (reference), `Assets/Scripts/UI/DebugPanelController.cs` (only if a setup button is
  needed), `Assets/UI/Kit/THEMES.md`, `Assets/Resources/UI/Themes/`,
  `.claude/rules/unity-conventions.md`
- May write: style code in the files listed above, `Assets/Scripts/UI/UiKitTheme.cs`
  (new tokens only), `Hearth.asset`, `Greybox.asset`, `Assets/Tests/EditMode/`

## Out of scope
- Shop logic, prices, generation (shops keep using `WeaponGenerator.GenerateFromDefinition`).
- Combat and reward screens (046); dungeon / resource encounter screens; message board;
  debug panel styling.
- New behaviour, animation, building art; writing `memory/ui-style.md`.

## Notes
- If the work outgrows one session, finish VillageView, Market, Blacksmith and the
  Wandering Merchant first and report; the producer splits the rest into a follow-up.
- If a screen can't take the kit without a behaviour or layout change, stop and report it
  (ui-engineer takes that part).
- Added UiKitTheme tokens (default = old literal; set in Hearth and Greybox): villageBackground, merchantBackground, establishmentStrip, stripText, stripCurrentText, subtitleText, statusText, buyButton, sellButton, rowLocked. Inn HP text uses the `hp` token (red in Hearth).
- [ ] (manual, Miles) Editor Game view, Hearth, iPhone 9:16 and desktop: Village hub, Market, Blacksmith (craft + upgrade), Alchemist, Inn, Tavern, Quest Board, Merchant card incl. an unaffordable item. Market/Merchant rows are 210 tall in Hearth (186 in Greybox), so check the 5-row Market panel fits. No Unity MCP screenshots (Editor closed).
- Approved for merge (Miles, 2026-12-10).
