# UI Style Guide

**Owner: Miles.** The single source of truth for the game's look. The UI Stylist applies
changes made here across every screen; the UI Engineer never picks colors or fonts.

**Theme: Hearth** (picked by Miles, 2026-12-09). It's built from the in-house kit in
`Assets/UI/Kit/`; the values live in `Assets/Resources/UI/Themes/Hearth.asset`, which is
the active theme on `Assets/Resources/UI/UiKit.asset`. Screens read colours, fonts and
sprites from the theme and never hardcode them. `Greybox` is the old look and stays only
for comparison.

## Palette
- Background #1B1410, surface #3A2C22.
- Primary #8A5A24, accent (titles) #F2C46D.
- Text #FBF3E4, muted text #D6C6AE.
- Danger and HP #FF9C8A (HP is red; player and enemy HP bars both red; Miles, 2026-12-10),
  reward #C6E58B.
- Rarity: Plain #B3B3B3, Tempered #59BF66, Runed #4D8CF2, Relic #A666E6, Exalted #F2A633.
  These theme values are the rarity colours for restyled screens (Miles, 2026-12-10); the older
  `ItemRarityInfo` values remain only in Greybox and unstyled screens.

## Fonts
- Titles: Noto Serif Bold. Body and bold: Noto Sans (OFL); Noto Sans Mono supplies the arrow.
- Sizes: title 64, card title 52, prompt 44, button 40, stat 38, label 34, body 32,
  caption 30, badge chip 26.
- Damage numbers: Noto Sans Bold; hit 54, miss 40, DoT tick 34, status 44. Colours: player
  hit #FBF3E4, enemy hit #FF9C8A, miss #D6C6AE, DoT tick #C6E58B, status / REVIVED! #F2C46D.

## Spacing
- Card caption padding 24. Row heights are never below the old ones and grow to fit
  wrapped text. Other padding and gutters are unchanged from greybox.

## Cards
- Full-bleed art, a themed caption panel at 84% opacity, a tinted action banner and odds
  chip, and a near-black gap between cards.
- Cut corners with a 3px rim.
- Odds chips: Likely #2F7A3A, Risky #8F6410, Long shot #A3302A.

## Buttons
- Primary fill with a lighter rim; separate pressed, disabled and hover art. Cut corners,
  3px rim.
- Tabs use the selected / unselected tab colours.
- Hold-to-commit progress style: designed when hold-to-commit is specced (not built; cards commit on a tap).
