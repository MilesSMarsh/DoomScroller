# Doom Scroller

**Play in your browser:** https://kingmeelo.itch.io/doom-scroller

**Watch the trailer:** https://youtu.be/NJ_eTljZb1w

[![Doom Scroller trailer](https://img.youtube.com/vi/NJ_eTljZb1w/hqdefault.jpg)](https://youtu.be/NJ_eTljZb1w)

Doom Scroller is an RPG that plays like a social feed. Every post is an encounter: a monster,
a treasure chest, a dungeon, a merchant. Scroll until something looks worth it, tap in, and
watch your hero fight it out with whatever you've got equipped. You win by building a better
loadout, not by fast fingers.

## Controls

| On iPhone | In the browser |
|---|---|
| Swipe up / down to scroll the feed | Click and drag up / down |
| Swipe sideways to move between pages (fight → rewards, dungeon rooms, Village buildings) | Click and drag sideways |
| Tap a card's button to commit | Click it |

The mouse wheel doesn't scroll the feed; drag instead.

## How to play

**1. Read the card.** Each card shows what it is, what it might drop, and, for fights, your
odds against it:

- **Likely**: you should win.
- **Risky**: it could go either way.
- **Long shot**: you'll probably lose.

The odds come from practice fights run with your current gear, so they change when your
loadout or health does.

**2. Commit.** Tapping a card's button commits you. There's no backing out once a fight starts.

**3. Watch the fight.** Fights play out on their own: your weapon's attacks and your
abilities fire on their own timers. You don't control anything mid-fight. Everything is
decided by your gear and stats.

**4. Collect.** Win, then swipe sideways to the reward page. Loot comes in rarities, and
every item rolls its own stats and abilities, so two drops of the same weapon can be
very different.

## Health: losing hurts

- **Losing a fight lowers your max HP** by a quarter of your full health. It comes back slowly
  over time, even while you're away.
- Max HP never drops below **20%**. At that point, **Ambush** cards stop appearing in your feed.
- **Revive Draughts** bring you back once per fight if you'd die. They're used automatically;
  you can turn that off in the Potions tab.
- **Restoration Potions** heal you directly.
- You start with 3 of each.

## Things you'll find in the feed

- **Enemies** and **Ambushes**: straight fights.
- **Treasure**: free loot.
- **Dungeons**: a run of rooms (fights, rests, treasure), one page at a time. Losing or leaving
  ends the run.
- **Resource nodes**: hit them as hard as you can before time runs out. The more damage you
  deal, the more materials you get.
- **Wandering Merchants**: a few items for sale, different every time.
- **The Village card**: tap it to enter the Village.

## Your profile

Open your profile to manage your hero:

- **Equip** weapons and gear. You start with a wooden sword.
- **Spend attribute points**, earned as you level up from fights.
- Check your **abilities**, **potions** and **materials**.

## The Village

Tap the Village card when it shows up in your feed, then swipe between the buildings:

- **Tavern**: refills your Revive Draughts.
- **Inn**: a place to rest.
- **Market**: buy gear with gold.
- **Blacksmith**: craft weapons from materials, **Empower** them, or **Reroll** their abilities.
- **Alchemist**: upgrade your Revive Draughts so they bring you back with more HP.

## Tips

- A Long shot isn't impossible, but a loss costs max HP. Fight Likely cards while you
  recover.
- Gear matters more than anything. If the feed feels too hard, visit the Blacksmith or
  the Market.
- Save materials: the Blacksmith and Alchemist both use them.

## Your account and saving

- **You need an account to play**, on iPhone and in the browser. The first time, pick a
  username and password and tap **Create account**; after that you stay logged in.
- **One account, both platforms:** log in with the same username on iPhone or in the
  browser and you get the same hero and progress.
- **Saved online:** progress saves to the server as you play, so you need a connection.
- **Log out** from your profile. Logging back in brings your progress back.
- **No password reset yet** while the game is in testing: if you forget your password,
  make a new account.

---

## Building the game

- **iPhone** (on the Mac): `tools/build-ios.sh --release --server-url https://api.fealtygames.net`,
  then `tools/build-ios-xcode.sh dev|testflight`.
- **Browser** (itch.io): `tools/build-webgl.sh --release --server-url https://api.fealtygames.net`
  → `Builds/WebGL.zip`. Add `--offline` instead for the offline demo.

Working on the game? See [`docs/crew.md`](docs/crew.md).
