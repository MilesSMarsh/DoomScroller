# Doom Scroller UI kit themes

**Switch theme:** select `Assets/Resources/UI/UiKit.asset`, drag a theme from
`Assets/Resources/UI/Themes/` into **Active Theme**, then press Play. Default: Hearth.

**Regenerate sprites and prefabs:** menu Doom Scroller > UI Kit > Regenerate. Existing themes
and `UiKit.asset` are kept; delete a theme first to recreate it from the generator.

`Greybox` is the old look. Draft entries for `memory/ui-style.md` (paste the winner's):

| | Hearth | Moonlit | Wildwood |
|---|---|---|---|
| Background / surface | #1B1410 / #3A2C22 | #0E1424 / #222E4A | #101A14 / #24362A |
| Primary / accent (titles) | #8A5A24 / #F2C46D | #2D5FA8 / #8FD3E8 | #3F6B46 / #DDB778 |
| Text / muted | #FBF3E4 / #D6C6AE | #F1F5FF / #B4C0DA | #F4F1E6 / #C2CBB8 |
| Danger and HP / reward | #FF9C8A / #C6E58B | #FF9AA2 / #9FE6C4 | #FFA38F / #D5E88F |
| Likely / Risky / Long shot | #2F7A3A / #8F6410 / #A3302A | #1F7A5C / #8A650F / #A8324A | #37763A / #866316 / #9E3B2C |
| Title face | Noto Serif Bold | Noto Sans Bold | Noto Serif Bold |
| Corners and borders | cut corners, 3px rim | rounded 28px, 3px rim | rounded 10px, double line |

All three share:
- **Palette:** rarity Plain #B3B3B3, Tempered #59BF66, Runed #4D8CF2, Relic #A666E6, Exalted #F2A633
  (in the theme assets; no restyled screen reads them yet).
- **Fonts:** Noto Sans body and bold (OFL; Noto Sans Mono supplies the arrow). Sizes: title 64,
  card title 52, prompt 44, button 40, stat 38, label 34, body 32, caption 30, badge chip 26.
  Damage numbers: not covered by the kit yet.
- **Spacing:** card caption padding 24; row heights never below the old ones and grow to fit
  wrapped text. Other padding and gutters are unchanged.
- **Cards:** full-bleed art, themed caption panel at 84% opacity, tinted action banner and
  odds chip, near-black gap between cards.
- **Buttons:** primary fill with lighter rim; separate pressed, disabled and hover art.
  Tabs use the selected / unselected tab colours. Hold-to-commit: not covered yet.
