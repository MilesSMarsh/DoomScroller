# 061 — Boss card, Region Gate card and boss fight presentation

**Owner:** ui-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#boss-types (Solo boss), #what-the-player-sees
**Depends on:** 053, 060, 074

## Goal
A boss card reads as a boss: the player sees how worn down it is, that it heals over time,
its big loot and rare key-item drop, and that beating it unlocks the next region and opens the Region Gate; the fight
opens and closes with the boss's own lines, and the Region Gate card reads as the way on.

## Acceptance criteria
- [ ] Boss card variant in `FeedCardView`: name + epithet, remaining-HP bar and percent,
      "Recovers over time" line, reward line (loot package and "Rare: <key item>,
      crafting material"), unlock line until first beaten ("Beat it to unlock <next region>"), win-odds badge, Fight button, times-beaten count once beaten.
- [ ] Fight screen: intro line before the replay starts; the enemy HP bar starts at the
      boss's remaining HP out of its max; after the replay, the victory or defeat line,
      damage dealt and boss HP left.
- [ ] Reward page: the key item highlighted when it dropped; on the first win, "<region> unlocked: take
      the Region Gate or travel from the Village's Crossroads" (on `regionUnlocked`; a
      win with no next region shows no unlock line).
- [ ] Region Gate card variant: title, destination name, description, Enter button
      (074's quick travel). Closed gate: "The road to the <region> isn't open yet", no
      action button.
- [ ] Crossroads (053, Village section): each region row shows its boss status (Not yet
      beaten / Beaten / Gate open) via the model's `ExtraText` hook; locked rows name the
      boss to beat ("Beat <boss> to unlock").
- [ ] Kit only, existing tokens; no `LegacyRuntime.ttf` or `Color` literals; token needs
      listed for 062. Text logic in plain C# with EditMode tests (lines for each boss and
      gate state, percent formatting, closed gate). Full
      `tools/run-editmode-tests.sh` passes.
- [x] (manual, Miles) Editor, iPhone 9:16, Hearth: Debug "Set boss HP 10%", boss card
      shows ~10%; fight it; win shows the unlock message; the gate card is next;
      Enter it and land in the Forest with only Forest cards. Debug "Defeat boss (open
      gate)" in the Forest shows the closed Desert gate. Agent attaches Unity MCP
      screenshots if available.

## Context
- Memory: memory/systems.md (Feed; Combat; UI kit), memory/ui-style.md (read only)
- May read: `Assets/Scripts/Feed/FeedCardView.cs`, `Assets/Scripts/Encounters/CombatResolutionView.cs`,
  `RewardChestView.cs`, `Assets/Scripts/Combat/CombatPlaybackView.cs`,
  `Assets/Scripts/Progression/BossProgress.cs`, `RegionProgress.cs`, 053's Crossroads files (model + `VillageCrossroadsView.cs`),
  `Assets/Scripts/UI/UiKit*.cs`, `Assets/UI/Kit/THEMES.md`
- May write: those view files and 053's Crossroads view/model (presentation only), new `Assets/Scripts/UI/Boss*` /
  `RegionGate*` models, `Assets/Tests/EditMode/`

## Out of scope
- New tokens (062), boss or gate art, intro/teleport animation or VFX, fight and gate logic.

## Notes
- Parallel: pair with 059 follow-ups or an analyst; not with 060.
- Token needs for 062: boss HP bar uses `barTrack`/`enemyHpFill`; gate banner uses `village`; key-item caption uses `goldText`; boss/gate want dedicated tokens and sprites.
- [ ] (manual, Miles) Editor, iPhone 9:16: boss card (bar, lines, caption fit in the 40% band), fight intro/outcome lines, key item highlight and unlock note on the reward page, gate card open/closed, Crossroads boss status rows.
- Reward-page unlock note is skipped for a recovered (pending) boss fight whose region was already unlocked on load.
- Approved for merge (Miles, 2026-12-11).
