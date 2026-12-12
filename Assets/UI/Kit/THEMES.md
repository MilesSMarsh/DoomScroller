# Doom Scroller UI kit themes

**Switch theme:** select `Assets/Resources/UI/UiKit.asset`, drag a theme from
`Assets/Resources/UI/Themes/` into **Active Theme**, then press Play. Active: Hearth.

**Regenerate sprites and prefabs:** menu Doom Scroller > UI Kit > Regenerate. Existing themes
and `UiKit.asset` are kept; delete a theme first to recreate it from the generator.

`Greybox` is the old look, kept as a fallback and for comparison (square sprites, Unity's
built-in font). Hearth (`Hearth.asset`, `Chamfer` sprites):

| | Hearth |
|---|---|
| Background / surface | #1B1410 / #3A2C22 |
| Primary / accent (titles) | #8A5A24 / #F2C46D |
| Text / muted | #FBF3E4 / #D6C6AE |
| Danger and HP / reward | #FF9C8A / #C6E58B |
| Likely / Risky / Long shot | #2F7A3A / #8F6410 / #A3302A |
| Title face | Noto Serif Bold |
| Corners and borders | cut corners, 3px rim |

- **Palette:** rarity Plain #B3B3B3, Tempered #59BF66, Runed #4D8CF2, Relic #A666E6, Exalted #F2A633
  (in the theme assets; no restyled screen reads them yet).
- **Fonts:** Noto Sans body and bold (OFL; Noto Sans Mono supplies the arrow). Sizes: title 64,
  card title 52, prompt 44, button 40, stat 38, label 34, body 32, caption 30, badge chip 26.
  Damage numbers (tokens `damageFont`, `damage{Hit,Miss,Dot,Status}Size`, `damagePlayerHit`,
  `damageEnemyHit`, `damageMiss`, `damageDotTick`, `damageStatus`): Hearth uses Noto Sans Bold, sizes
  54 / 40 / 34 / 44; player hit text, enemy hit danger, miss muted, DoT tick reward, status accent.
- **Spacing:** card caption padding 24; row heights never below the old ones and grow to fit
  wrapped text. Other padding and gutters are unchanged from greybox.
- **Cards:** full-bleed art, themed caption panel at 84% opacity, tinted action banner and
  odds chip, near-black gap between cards.
- **Buttons:** primary fill with lighter rim; separate pressed, disabled and hover art.
  Tabs use the selected / unselected tab colours. Hold-to-commit: not covered yet.
- **Boss, Region Gate, Crossroads tokens (062):** `bossCardFrame` (caption panel tint on Boss cards;
  Hearth primary #8A5A24 at 88%), `bossCardRim` + sprite `bossRim` (hollow 9-sliced placeholder frame around the whole Boss card, not
  dimmed when locked; Hearth accent #F2C46D, Greybox gold), `bossHpFill` (boss HP bar; Hearth danger #FF9C8A), `gateCardOpen`
  (surface #3A2C22 at 90%), `gateCardClosed` (background #1B1410 at 92%), `crossroadsLockedRow`
  (near-black row), `crossroadsCurrentMarker` ("You are here"; Hearth accent #F2C46D). Greybox
  defaults equal the values the views used before.
