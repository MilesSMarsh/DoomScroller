# Systems

One entry per system: what it does now, how it works, key files, and where it differs
from `docs/gdd/GDD.md` ("Gap"). Describes the current game, not a history. The Producer
rewrites an entry in place when a feature merges.

All paths are under `Assets/Scripts/` unless noted. Single scene: `Assets/Scenes/SampleScene.unity`.

## Combat
- Shared library `CombatCore/` (asmdef `DoomScroller.CombatCore`, no Unity references,
  C# 9, .NET Standard 2.1-safe so the server can compile it). `CombatSimulator.Resolve(
  FightInput)` resolves a whole fight from plain data (player side, enemy side, `int`
  seed, armed Revive) into a `FightResult` (outcome, ordered `CombatBeat[]`, Revive
  fired + beat index, final HP); both round-trip through `JsonUtility`.
- Event-loop sim: each weapon basic attack and each ability is its own timer; soonest
  resolves next. 8% miss, ±15% variance, banker's rounding. `MaxBeats = 200` guard
  decides by HP fraction. Abilities always auto-cast; no player input mid-fight.
- Revive: fires automatically once per fight on death, restoring `revivePercent` of the
  fight's start HP (rounded up, min 1). Armed = a Revive is carried and
  `GameSettings.AutoConsumeRevivePotions` is on (default on, saved in `SaveData`;
  toggle in the Potions tab).
- `Combat/FightInputBuilder` builds `FightInput` from `PlayerLoadout` +
  `PlayerAttributes` + `EncounterData`/`DungeonStep`/resource node + start HP; used by
  `CombatResolver`, `WinOddsEstimator`, dungeon and resource-node views. An optional
  enemy start HP (`EnemySideInput.startHp`, 0 = full) lets a boss fight from its
  remaining HP; `FightResult.finalEnemyHp` reports where it ended.
- Feed fights (Enemy/Ambush cards) resolve on the server: on tap-in
  `CombatResolutionView` asks `Encounters/ServerFightService` to `POST /fights` with a
  fight id made once per tap-in (reused by every retry; a 409 is resent up to 2 times)
  and armed-Revive = `AutoConsumeRevivePotions`. `ApplyCommitted` applies the server's
  HP loss and Revive use to the local profile once per fight id and takes the new
  revision (`ProfileController.TakeServerRevision` → `ProfileSync.SetRevision`); rewards
  still roll on the device and save normally. No Leave button during a server fight. A
  network failure raises 014's connection-lost screen; after Retry reloads the profile
  the same fight id is resent. A 400 (Ambush, or an encounter missing from
  `Server/data/encounters.json`) falls back to a device-resolved fight with the local
  defeat penalty. After the replay the fight is acknowledged (fire and forget).
- Pending fight: `EncounterFlowController` runs `GET /fights/pending` after the profile
  loads, hides the feed meanwhile, and replays an unacknowledged fight via
  `CombatResolutionView.ShowPending` (no re-apply; start HP rebuilt as current + 10%
  penalty on a loss, Revive bar assumes 50%), then acknowledges it. Unknown encounter →
  acknowledged and skipped.
- Playback: device fights (dungeon steps, fallbacks) resolve up front via
  `CombatResolver.ResolveEncounter`/`ResolveStep` (device `System.Random` seed);
  `CombatPlaybackView.Play` replays a finished `FightResult` beat by beat (lunges, UGUI
  projectiles, damage numbers, cooldown bars from beat timing). `FightReplay` (pure) maps
  a result to the HP timeline, Revive HP and close-call flag; "REVIVED!" plays at the
  fired beat; on device fights the carried Revive is consumed only if the result says it
  fired (`consumeRevive: false` for server fights, already spent). Resource nodes still
  run `PlayTimedWindow` off a `CombatSimulator.RunForDuration`.
- Enemies: one flat basic attack plus per-damage-type multipliers
  (`damageTypeModifiers`); no armour or abilities.
- Win odds: `WinOddsEstimator.Estimate` runs 64 seeded practice fights
  (`DefaultRunCount`), no revive, and returns the win fraction plus a `WinOddsTier`:
  Likely >= 0.70, Risky >= 0.40, else Long shot. Non-fight types (Treasure, Tavern,
  Resource, Landing, WanderingMerchant, and Dungeon for now) skip the sim and return
  1 / Likely.
- Fight screen pages sideways to the reward page only after a win; during a fight, after
  a loss, and on Treasure (pinned to the reward page) the live drag is clamped to
  reachable pages (`CombatResolutionView.ClampDragX`).
- Key files: `CombatCore/CombatSimulator.cs`, `CombatCore/FightInput.cs`,
  `CombatCore/FightResult.cs`, `CombatCore/CombatBeat.cs`, `CombatCore/CombatStats.cs`,
  `Combat/FightInputBuilder.cs`, `Combat/CombatResolver.cs`,
  `Combat/WinOddsEstimator.cs`, `Combat/CombatPlaybackView.cs`, `Combat/FightReplay.cs`,
  `Encounters/CombatResolutionView.cs`, `Encounters/ServerFightService.cs`,
  `Encounters/EncounterFlowController.cs`, `Encounters/DungeonStepPageView.cs`.
- `CombatCore/LoadoutMapper` maps saved items to the player side of `FightInput`; the
  server uses it.
- Gap: Ambush cards still resolve on the device (server answers 400; all 22 Enemy, 5
  Ambush and 2 Boss cards are in `encounters.json`; Miles wants the server to resolve
  Ambush — backend task, no spec yet). Dungeon and resource-node fights
  stay on the device. `FightInputBuilder` still has its own copy of the item mapping
  (Miles approved making it delegate to `LoadoutMapper`; no spec yet). Pending-fight
  launch flow (view/coroutines) has no EditMode coverage. No 2x speed or skip. Revive is
  armed by a global setting, not a per-card toggle.

## Health, loss and regen
- Persistent max HP with a 20% floor (`FloorFraction = 0.2`); `IsAtFloor` is true when
  current max <= floor (the feed uses it to block Ambushes). Server (055, GDD numbers):
  a loss drops max HP by 10% of true max (half-to-even, floored at 20%; a loss at the floor
  changes nothing); regen 1% of true max per 36 s (`ProfileOptions.RegenPercentPerInterval`,
  env `REGEN_PERCENT_PER_INTERVAL`/`REGEN_INTERVAL_SECONDS`; the clock advances only by
  whole paid intervals), so full recovery takes ~48 min. The client mirror
  (`PlayerHealth.DefeatPenaltyFor`/`FloorFor`, same rounding) uses the same numbers for
  device-resolved fights and dungeon rooms; regen % and interval are serialized on
  `ProfileController` (defaults 1% / 36 s) and run on server time:
  `PlayerHealth.SetServerTime` applies an offset from the server UTC, so the device
  clock changes nothing. Current max HP is taken from the server after load and every save.
- Key files: `Progression/PlayerHealth.cs`, `Inventory/ProfileController.cs`.
- Potions: two `ItemData` types in `Resources/Items/` — Revive Draught
  (`potion_revive`, `potionAmount` 30) and Restoration Potion (`potion_restoration`,
  restores a flat 25 HP). A new game starts with 3 of each via
  `ProfileController.startingInventory` (SampleScene); a type is "known" (Tavern refills
  Revive, Alchemist upgrades it) only if it's in the starting inventory. Loaded saves keep
  their saved known-potion list. Starting inventory is the only Restoration source.
- Gap: Restoration is a flat `potionAmount` HP; GDD wants a % of true max. Restoration
  25 HP and potion gold values (Revive 40, Restoration 20) are placeholders without
  economy-balance-analyst sign-off. No shop sells potions yet.
- Rewards scale with max HP: `Progression/RewardScaling.Factor` = current max / true max.
  XP and gold are multiplied by it, and each rolled item/material is kept with that
  probability, at the one grant point per path (fight win in `CombatResolutionView`,
  Dungeon rooms/final chest, Resource nodes). Feed cards show the scaled XP and gold.
- Gap: Inn 2×/3× offline multiplier.
- Revive: restores a percent of the fight's start HP (see Combat):
  the asset's `potionAmount` (30) is the base percent, +10 per Alchemist level
  (`RevivePercentPerLevel`), 7 levels, capped at 100. Carry cap is 3 for every potion
  type (`GetRefillCapacity`); Tavern refills to 3. Potions tab shows "Revives at N% HP".
  Save stores the level in `PotionUpgradeEntry.qualityLevel` (old flat-HP saves not
  migrated).

## Feed
- Infinite vertical feed drawn from the player's current region (051):
  `Feed/RegionDefinition` assets (`Resources/Regions/`, order, encounter list, per-type
  weights, `Validate()`) loaded by `Feed/RegionCatalog`; `Feed/RegionFeedDrawer` picks a
  type by weight, then a card from that type's shuffle bag. Encounters in no region are
  never drawn (one warning). No region assets → all non-Landing cards at uniform weight
  (one warning). `Progression/RegionProgress` + `SaveData.currentRegionId` /
  `unlockedRegionIds` (old saves load into the order-1 region). Travel
  (`FeedController.RebuildForRegion`) clears every card and redraws. Debug panel: "Set boss HP
  10%", "Defeat boss (open gate)" (059 dev endpoints online, local offline), "Travel: next region".
- Region travel (053): the Village's last page, Crossroads (`Encounters/VillageCrossroadsView`,
  model `UI/CrossroadsModel`), lists regions in order: current, unlocked (Travel →
  `RegionProgress.TravelTo`, back to the feed, which rebuilds), locked. Fully hidden
  until the order-1 (Green Valley) boss has been beaten once; re-checked on every
  `VillageView.Show`. Unlocked rows show boss status (Not yet beaten / Beaten / Gate
  open); locked rows say "Beat <previous boss> to unlock".
- Boss/gate flow (060): `Feed/BossGatePlacer` (called by `FeedController.DrawNext`; the
  shuffle is `DrawRegular`) puts the boss in at `bossChancePerCard`, guaranteed after
  `bossGuaranteeAfterCards`, never in a new game's first 10 cards or twice in the live
  window; after the first boss win the gate is the next card, shown once and never
  redrawn (closed gates too; a queued gate isn't saved). Counters live in `SaveData` (saved with the next
  normal save). `Progression/BossProgress` keeps boss HP/defeats/opened gates (server
  numbers overwrite local estimates); boss fights go through `POST /fights` from
  remaining HP (a 400 shows an error, no device fallback online); `Progression/BossLoot`
  rolls the key item at chance × reward factor. A boss win unlocks the gate's target
  (074): online from the fight response's `unlockedRegionIds`
  (`RegionProgress.ApplyServerRegions`), offline locally; the player stays put. Gate
  Enter → `Encounters/RegionGateService` → `TravelTo` (locked target = not open, no
  server call). Old saves with an open gate get its target unlocked on load. Tests
  `BossFlowTests`.
- Boss/gate presentation (061): boss card shows name + epithet, remaining-HP bar and %,
  "Recovers over time", loot and "Rare: <key item>" lines, "Beat it to unlock <region>"
  until first beaten, then "Beaten Nx"; odds badge and Fight button. Fight screen opens
  with the boss's intro line, starts the enemy bar at remaining HP, and ends with the
  victory/defeat line, damage dealt and HP left. Reward page highlights a dropped key
  item and, on the first win, says the next region is unlocked (skipped for a recovered
  pending fight). Gate card: destination + Enter; closed gate: "The road to the <region>
  isn't open yet", no button. All text in plain `UI/BossText` (tests
  `CrossroadsModelTests`); `FeedCardView.SetBossContext` passes boss progress and catalog.
- Regions: `Region_GreenValley` (order 1, 24 cards, enemy HP 20–100) and `Region_Forest`
  (order 2, 20 cards: 9 Enemy, 2 Ambush, 4 Resource, 1 Treasure, 2 Dungeon + shared
  Merchant/Tavern; HP 105–290). Card lists and `difficultyTier` per card in
  `memory/content.md`. Type weights are placeholders for 066.
  Bosses (058): Green Valley `Boss_UlmarStormRoc` (key item `RocPinion`, 35%), Forest
  `Boss_TorvunRootbackGolem` (700 HP / 28 dmg, key `GolemCore`, 30%); keys are Relic,
  gold value 0; boss regen 10%/h; `bossChancePerCard` 0.05, guarantees 20 (placeholders).
  Gap: GDD wants a 30-card cooldown after each boss win; the boss can return at once (068).
  Gates: `RegionGate_ToForest` → forest; `RegionGate_ToDesert` → desert (no asset, closed).
  Ten later-region cards (Frost/Ember/Cinder/Sulfur/Sunken) are in no region, so they never
  draw. Card shows title, art, live reward line from its loot table,
  odds badge, typed action button. A tap commits — no hold.
- Odds badge: `WinOddsEstimator` tier word only (Likely / Risky / Long shot), placeholder
  per-tier colours from static `FeedBadge` (in `FeedCardView.cs`). Hidden on non-fight
  cards, Dungeon included. Start HP = `Health.CurrentMaxHealth`. Visible cards
  re-estimate on loadout change and when current max HP changes (defeat, regen, heal,
  Constitution); `Feed/MaxHealthChangeTracker` skips `Health.Changed` events that leave
  it unchanged.
- Draw rules: `FeedDrawRules.IsDrawable(type, playerAtFloor, ambushGraceActive)` blocks
  new Ambush draws while `Health.IsAtFloor` or during the Ambush grace; the drawer skips
  undrawable types (no forced replacement) and logs a warning if nothing is drawable.
  Ambushes already in the live window are not removed when the player hits the floor.
- Ambush grace (071): plain `Feed/AmbushGrace` counts cards shown (Landing excluded);
  no Ambush while lifetime < `newAccountAmbushGraceCards` (30) or session <
  `sessionAmbushGraceCards` (10). On profile load the session restarts only if server time
  is at least `sessionGraceResetMinutes` (60) past `sessionGraceStartedUtc`, so reopening
  within the hour gives no fresh grace. Server time via `PlayerHealth`'s offset (device
  UTC offline). `SaveData.lifetimeCardsShown`/`sessionCardsShown`/`sessionGraceStartedUtc`
  (old saves = 30 lifetime); server guard 072 stops uploads lowering them. Debug panel
  shows both counters and minutes to reset. Tests `FeedDrawRulesTests`.
- Swipe pressure and streaks (054): `Feed/SwipePressure` counts cards swiped past
  (pressure) and cards shown under `quickSwipeSeconds` (quick-swipe pressure);
  `Progression/NoRiskStreak` counts back-to-back Treasure/Resource plays (skips don't
  reset it). Pressure and streak each multiply Treasure/Resource draw weight down to
  their floors; quick-swipe pressure raises Ambush weight to a low cap. Committing an
  Enemy/Ambush/Boss at or above `pressureResetMinTier` (by `EncounterData.difficultyTier`
  Easy/Base/Stretch, placeholder tags) clears pressure and streak. Rewards are never cut
  by the streak. All numbers in `Resources/FeedTuning.asset` (placeholders); state saved
  in `SaveData`. Debug panel shows pressure/streak with a Reset button.
- Key files: `Feed/FeedController.cs`, `Feed/FeedDrawRules.cs`, `Feed/FeedCardView.cs`,
  `Feed/MaxHealthChangeTracker.cs`, `Feed/RegionDefinition.cs`, `Feed/RegionCatalog.cs`,
  `Feed/RegionFeedDrawer.cs`, `Feed/AmbushGrace.cs`, `Feed/BossGatePlacer.cs`, `UI/BossText.cs`,
  `Progression/RegionProgress.cs`, `Feed/FeedPager.cs`, `Input/TouchGestureService.cs`.
- Mouse-wheel scroll is off (`FeedController` `scrollSensitivity` 0) so the wheel can't
  leave the feed stuck between cards in the browser build.
- Gap: difficulty tags and type weights are placeholders (066/067); swipe-back
  history, hold-to-commit, Revive toggle, or first-session scripted cards. Badge colours
  still need ui-stylist. Device performance of the
  badge sims (64 per fight card) is unchecked. Odds-drop-after-defeat not yet seen on
  device: current encounter balance makes a tier change hard to trigger.

## Encounters and dungeons
- Types (`Feed/EncounterType.cs`): Treasure, Enemy, Dungeon, Tavern (Village), Resource,
  Landing, WanderingMerchant, Ambush, Boss, RegionGate. `Encounters/EncounterFlowController.cs`
  routes a committed card to its view.
- Boss/RegionGate data (057): Boss fields on `EncounterData` (HP regen %/h, epithet,
  intro/victory/defeat lines, `keyItem` + drop chance + rarity; `lootTable` is the loot
  package); gate fields `targetRegionId`/`targetRegionName`. `Editor/EncounterDataEditor`
  shows only the card type's fields. `RegionDefinition` holds `boss`, `gate`,
  `bossChancePerCard`, `bossGuaranteeAfterCards` (20), `gateGuaranteeAfterCards`;
  neither is in `cards`, and the shuffle never draws them. Validation: gate target is
  not its own region (missing target = closed gate, info); a boss must be above its
  region's Enemy HP/damage range.
- Key items: `MaterialDefinition.bossDrop` materials are never stocked by Market or
  Merchant, never rolled by generic/resource rolls, and can't be sold
  (`ItemData.IsBossDrop`); otherwise normal crafting materials.
- Dungeon: authored rooms (Fight/Rest/Treasure), each rolling whether it appears; horizontal
  paging; loss or leaving locks the run. `Encounters/DungeonGenerator.cs`, `DungeonView.cs`,
  `DungeonStepPageView.cs`.
- Resource node: timed damage-dealing minigame, stacked reward thresholds.
  `Encounters/ResourceEncounterView.cs`.
- Gap: dungeon run state isn't saved per room; no 3-minute background rule; equipment
  lock during a run should be verified. No Events type.

## Loot and items
- Every drop has a rarity and rolled stats/abilities. Weapons roll from authored
  `WeaponDefinition` pools; shops must use `GenerateFromDefinition`/
  `GenerateFromRandomDefinition`, never archetype `Generate` (only the fallback when
  no definitions load). Potions never drop.
- Loot tables with empty pools (all `Dungeon_*`, `Enemy_RogueSlime`) and
  `RewardGenerator.GenerateItem` (Market, Wandering Merchant) draw named items from the
  authored catalogs: `WeaponGenerator.GenerateFromRandomDefinition` and
  `EquipmentGenerator.GenerateFromRandomDefinition` (by category, from
  `Resources/EquipmentDefinitions`). Generic "{rarity} {slot}" items only appear when a
  category has no definition.
- Weapons are generated with `slotType = RightHand`.
- Key files: `Progression/RewardGenerator.cs`, `Progression/WeaponGenerator.cs`,
  `Progression/EquipmentGenerator.cs`, `Progression/MaterialGenerator.cs`,
  `Encounters/RewardChestView.cs`.
- Economy table v1: `docs/balance/economy-table.md` (model scripts in `docs/balance/tools/`):
  GV ~63 min to exit at ~level 13, Forest ~101 min at ~level 28; proposed gold/XP/items for
  every encounter, boss loot packages, key-item drop chance (35% GV / 30% Forest), shop
  prices. Recommendations only; applied by 067/068 after Miles approves.
- Region economy review: `docs/balance/region-economy.md` (model
  `docs/balance/tools/region_economy.py`): per-minute gold/XP/materials and clear time per
  region, boss cadence, recommendations R1–R13 (approved; R8/R9 dropped, R7 replaced by a
  30-card post-win boss cooldown). Card gold is on the table's scale; card XP is not yet
  halved, so regions clear in about half the target time (GV 33 / Forest 51 min) until 067.
- Gap: card XP not halved, GV typeWeights/loot counts off the table, shop prices and
  code values not on the table (067/068).
- Gap: GDD gear bands (GV Plain→Tempered, Runed extremely rare; Forest Tempered→Runed,
  Relic extremely rare; no Exalted) aren't in the data: most GV/Forest cards and both
  bosses drop Relic/Exalted, the Crypt's treasure room 30% Exalted; Market rolls any of
  Plain/Tempered/Runed and the Wandering Merchant any rarity in every region (067/068).
- Gap: drop rates don't scale with max HP.

## Profile and progression
- Profile screen over the feed (keeps scroll position): equip slots, abilities,
  attribute points, potions, materials. XP levels grant attribute points.
- Loads/saves through the server (see Save and persistence); `ProfileController.IsLoaded`
  / `Loaded` report when the profile is in. Nothing blocks input before then.
- Key files: `Inventory/PlayerLoadout.cs`, `Inventory/ProfileView.cs`,
  `Inventory/AttributesPanelView.cs`, `Progression/PlayerProgression.cs`,
  `Progression/PlayerAttributes.cs`, `Progression/StarterWeapon.cs`,
  `Inventory/ProfileController.cs`, `UI/NavBarController.cs`.
- New game (`StartFresh` only) adds and equips a Plain Hallow Wood Sword rolled by
  `Progression/StarterWeapon.Create` → `WeaponGenerator.GenerateFromDefinition`, from
  `ProfileController.starterWeaponDefinition` (scene: `WeaponDefinitions/WoodenSword`).
  It lands in `RightHand`. Unassigned → warning, starts unarmed. Loaded saves keep their
  loadout (no migration for saves without a weapon).
- Items only equip into slots their category allows (`ItemCategoryInfo.SlotsFor`):
  `Equip(item)` falls back to the first allowed slot when `item.slotType` isn't allowed.
  On load, an item saved in a disallowed slot (e.g. a weapon in Head) moves to its first
  free allowed slot, else is left unequipped.

## Crafting
- Blacksmith: craft from `RecipeDefinition`s with material prerequisites (recipe tree);
  Empower and Reroll via `WeaponUpgradeConfig`. Material rarity matches crafted rarity.
  Boss key items are ingredients in 4 recipes (see `memory/content.md`).
- Gap: GDD needs a Roc Pinion for every craft/Empower to Runed and a Golem Core for every
  one to Relic, and no Empower to Exalted; today only 2 Relic recipes use each key, Empower
  costs no materials, and key items must match the crafted rarity (067/068).
- Key files: `Encounters/VillageBlacksmithView.cs`, `Progression/WeaponUpgrader.cs`,
  `Progression/RecipeCatalog.cs`, `Inventory/RecipeDefinition.cs`.

## Village and shops
- Swipeable hub: Tavern, Inn, Market, Blacksmith, Alchemist, Quest Board. Wandering
  Merchant is a feed card with rolled stock.
- Key files: `Encounters/VillageView.cs` and `Village*View.cs`,
  `Encounters/WanderingMerchantView.cs`, `Progression/MarketGenerator.cs`,
  `Progression/WanderingMerchantGenerator.cs`, `Progression/PlayerWallet.cs`.
- Alchemist: one Revive upgrade track (+10 percentage points per level, "Maxed" at 100%).
  Costs (15 gold + 10/level, 2 materials + 1/level) and the Tavern per-level refill
  surcharge are placeholders.
- Gap: Quest Board is an empty shell. Buildings don't unlock progressively. Inn doesn't
  apply an offline regen multiplier. Prices don't follow the economy table yet (067/068).

## Social
- Tavern shows canned chatter (`MessageBoardGenerator.GenerateTavernChatter`). A
  per-encounter board (`Generate` + `MessageBoardView.Populate`) exists but has no caller.
- Key files: `Social/MessageBoardGenerator.cs`, `Social/MessageBoardView.cs`.
- Gap: GDD removes all canned/generated messages; real player chat with filter, report,
  block and moderation queue; separate authored keeper dialogue.

## Save and persistence
- Profile lives on the server as `SaveData` JSON (`JsonUtility`). At startup
  `ProfileController` needs a stored login (else `AccountState` = login required and the
  account screen shows), then `ProfileSync.LoadAsync`: existing → `LoadFromSave`,
  new player → `StartFresh`. Items re-link to their definitions by id via `Resources.LoadAll`.
- Saves: each `Changed` requests a debounced `PUT /profile` (1 s, at most one in flight,
  a change mid-save queues one more); `OnApplicationPause`/`Quit` flush. A 409 reloads
  the server profile, never overwrites. Server `healthCurrentMax` and time are applied
  after load and every save.
- Load/save failure logs a `[ProfileSync]` console warning and raises
  `ProfileController.ConnectionLost`; never starts fresh over the server profile. A 401
  returns `LoginRequired` instead (account screen, not connection-lost;
  `ReportConnectionLost` is ignored while login is required; a fight-commit loop waits
  for `Loaded` and resumes after login).
- Account screen: `UI/AccountScreenView.cs` builds a greybox blocker on the canvas at
  runtime, shown only while login is required: Username + masked Password (UGUI
  `InputField`, no TMP yet), Create account / Log in, busy state, one error line per
  `AuthError`, a "no password reset" line. Logic in `UI/AccountScreenModel.cs`. Profile
  shows "Logged in as <name>" and Log out (confirm via `UI/LogoutConfirmModel.cs`;
  hidden offline). `ProfileController.RegisterAsync`/`LoginAsync`/`LogoutAsync`; logout
  flushes pending saves first (`ProfileSync.FlushAsync`) and refuses if that fails.
- Connection-lost screen: `UI/ConnectionLostView.cs` builds a greybox full-screen blocker
  on the canvas at runtime (`RuntimeInitializeOnLoadMethod`, no scene edit), hooked to
  `ProfileController.ConnectionLost`. It covers the feed (scroll kept) and swallows taps;
  Retry re-runs `ProfileController.RunStartupAsync` ("Connecting..." meanwhile), hides on
  success, shows again on failure. State logic in `UI/ConnectionLostModel.cs`.
- A failed save keeps its local changes (`ProfileSync.HasPendingSave`; `Reset` keeps the
  dirty flag): the retry reloads but doesn't apply the server copy, and re-sends them.
- No local save: `SaveSystem` disk read/write is unused and an old `savegame.json` is
  ignored. The login token is in PlayerPrefs; on the Linux Editor PlayerPrefs
  (`prefs`) sit in the persistentDataPath folder
  (`~/.config/unity3d/DefaultCompany/DoomScroller/`), so deleting that folder (or Edit →
  Clear All PlayerPrefs) shows the account screen again.
- Key files: `Inventory/ProfileSync.cs`, `Inventory/ProfileController.cs`,
  `Progression/SaveData.cs`, `Progression/SaveSystem.cs`, `UI/ConnectionLostView.cs`,
  `UI/ConnectionLostModel.cs`, `UI/AccountScreenView.cs`, `UI/AccountScreenModel.cs`.
- Offline mode (`build-webgl.sh --offline` only): `ServerSession.CreateClient` uses
  `Network/LocalServerClient` instead of `ServerClient` only when the `DOOMSCROLLER_OFFLINE`
  define is set (logs `[Server] Offline mode: local profile`); every other build (iOS,
  WebGL, Editor) uses the server. Player id `"local"`;
  the profile JSON and revision sit behind `ILocalProfileStore`
  (`PlayerPrefsLocalProfileStore`, own keys, `PlayerPrefs.Save()` on every write so the
  browser keeps it). Load/save always answer 200 (save never 409s; a write that throws
  only logs a warning); an unparseable stored profile logs a warning and starts new.
  Server time = device UTC, so time-away regen is credited by `PlayerHealth` from
  `healthLastRegenUtcTicks` on the device clock. `CommitFightAsync` answers 400, so feed
  fights take the device fallback (local defeat penalty); pending is always empty; the
  connection-lost screen never appears. Clearing site data starts a new game. (037 will
  switch WebGL to the live server.) Key files:
  `Network/LocalServerClient.cs`, `Network/ILocalProfileStore.cs`,
  `Network/PlayerPrefsLocalProfileStore.cs`, `Network/ServerSession.cs`.
- Gap: server doesn't own dungeon state or daily reset. No loading overlay: input isn't blocked while the first load is in flight.
- Gap: client-authoritative economy (cheatable). After the server move the client still
  rolls rewards and runs shops and crafting, and uploads the whole save; only fights,
  seeds, HP loss, Revive use and current max HP (incl. regen) are server-owned.

## Server move (decisions)
- Server: self-hosted ASP.NET Core (.NET 10) in a container under `Server/`, compiling the
  shared Unity-free CombatCore source. Client code in `Network/` (`DoomScroller.Network`).
- Data: Postgres (in a container on the server box, not managed, to stay free); profile = today's `SaveData` as one JSONB document per player
  (with revision) plus a `fight_records` table. Docker Postgres for local dev. Proper
  tables come after the economy table.
- Identity: username + password accounts, login mandatory on iOS and web (no guest play).
  A saved token skips the account screen; no token or a 401 clears it and shows the
  screen. `/auth/anonymous` exists only for server tests/dev (`AUTH_ALLOW_ANONYMOUS`, off
  in prod compose). Game Center sign-in on iPhone later as an extra method (026 on hold).
- Accounts LIVE since 2026-12-10 (live check: anonymous 404, register/login same player,
  wrong password 401, itch.io origin allowed). QA 041 passed (EditMode, server tests,
  curl against the dev server, both WebGL builds). Cross-device play (iPhone ↔ itch.io,
  same account and save) verified by Miles. Old anonymous test saves are orphaned on the server (no
  account can reach them); a test account `deploycheck14694` exists.
- Gap: no password reset during testing (forgotten password = lost account); email reset
  is needed before soft launch.
- Accounts client logic (startup, register, login, logout) lives in plain
  `Inventory/AccountSession.cs` (EditMode-tested); `ProfileController` wraps it. A fight
  commit interrupted by a 401 resumes after login only for the same player; a different
  player drops it and returns to the feed (`Encounters/FightAccountGuard.cs`).
- Hosting: LIVE at https://api.fealtygames.net (Let's Encrypt via Caddy, auto-renew) on
  one AWS EC2 t3.small (x86_64, 2 GB + 2 GB swap), Ubuntu 26.04 LTS, us-east-2 (Ohio),
  Elastic IP, Postgres on the same box. New-experience AWS account on the free credits
  plan (no spend limit until a paid plan; credits at settings.aws.com → Billing). Only
  80/443 public; SSH restricted to Miles's IPv4 /32.
- CORS: browsers may call the API only from `CORS_ALLOWED_ORIGINS` (prod default: itch.io
  origins; ASP.NET Core policy in `Program.cs`, tests in `CorsTests.cs`). Live and verified.
  The live `.env` also allows `http://localhost:8000` and `http://127.0.0.1:8000` (local
  WebGL testing, Miles OK'd 2026-12-10).
- Combat: no manual ability casting, no mid-fight Revive prompt. Abilities auto-cast; a
  carried Revive auto-fires when `AutoConsumeRevivePotions` is on, until the per-card
  armed toggle exists.
- Authority: server owns fights, seeds, HP loss, Revive use and the regen clock; client
  owns rewards, shops and crafting (see Gap above).
- Built (server, deployed): accounts — `POST /auth/register`/`/auth/login` (username+password, PBKDF2, `accounts` table via `004_accounts.sql`), rate limits (per IP, per username failed logins → 429); `/auth/anonymous` only when `AUTH_ALLOW_ANONYMOUS` (false in prod compose). `Server/src/DoomScroller.Server/Accounts.cs`, tests `AccountTests.cs`.
- Built (server): `GET /health` (version, UTC time, DB reachable); `POST /auth/anonymous`
  (install id -> player id in Postgres `players`, nullable platform columns reserved for
  later linking) issuing a JWT signed with `JWT_SIGNING_KEY`; every other endpoint needs
  the token (401), e.g. `GET /auth/me`. Env-var config, SQL migrations in
  `Server/src/DoomScroller.Server/Migrations/`, xUnit tests; `tools/run-server-dev.sh`
  (port 8088; rebuild the image after server changes), `tools/run-server-tests.sh`.
- Built (client): `Network/ServerSession` creates the client at startup (no scene object;
  `CreateClient(offline)`) and exposes `ServerSession.Client` (`IServerClient`), which
  has `RegisterAsync`/`LoginAsync` (typed `AuthError`), `Logout()`, `Username` and a
  `LoginRequired` event. `ServerClient` keeps token, player id and username in
  PlayerPrefs (`PlayerPrefsCredentialStore`); a missing token or a 401 clears the token
  and raises `LoginRequired` (no retry). `LocalServerClient` is always logged in as
  "local". Base URL
  and timeout from `ServerSettings` (`Resources/ServerSettings`; none authored, so it
  falls back to http://localhost:8088, 10 s). Key files: `Network/ServerClient.cs`,
  `Network/IServerClient.cs`, `Network/UnityWebRequestTransport.cs`,
  `Server/src/DoomScroller.Server/Auth.cs`.
- Built (server profile): `GET /profile` returns the player's `SaveData` JSON (one
  JSONB row per player in `profiles`), revision and server UTC time, or a new-profile
  marker; `PUT /profile` stores the whole save, 409 on a stale revision, 400 on
  malformed JSON or over `MaxDocumentBytes` (1 MB). Server owns the regen clock
  (`healthLastRegenUtcTicks` set from server time) and current max HP: uploads can't
  change `healthCurrentMax` (regen from server time applied, capped at
  `healthTrueMax`, 20% floor); only a new profile takes the client value, clamped.
  Regen 1% of true max per 36 s from `ProfileOptions` config (055). The game uses it via `ProfileSync`
  (see Save and persistence). Key files:
  `Server/src/DoomScroller.Server/Profile.cs`, `Migrations/003_profiles_and_fights.sql`,
  `Server/tests/fixtures/` (sample save).
- Built (encounter data): `EncounterData.Id` = asset name. `Editor/EncounterDataExporter`
  (menu DoomScroller > Export Encounter Data, or batch `ExportBatch`) writes
  `Server/data/encounters.json` (id, type, enemy HP/damage/speed, damage-type
  multipliers; Boss entries add HP regen) for every fight-type encounter, and
  `Server/data/regions.json` (id, order, card ids, boss id, gate id, gate target); an
  EditMode test fails if either committed file is stale. The server loads it at startup (`Encounters.cs`).
- Built (server fights): `POST /fights` (client fight id GUID, encounter id, armed-Revive
  flag) builds `FightInput` from the stored profile (via `LoadoutMapper`) and the cached
  encounter data, draws the seed, runs CombatCore, and in one transaction writes the
  `fight_records` row and updates the profile (10% max-HP loss on defeat, Revive
  consumed only if it fired, revision bumped); returns the `FightResult` and new
  revision. Same fight id returns the stored result (no reroll, no double penalty).
  Revive armed only if the flag is set and the profile carries one. Only Enemy
  encounters resolve; Ambush and other types, unknown ids, or no profile → 400, profile
  untouched. `GET /fights/pending` returns the unacknowledged fight;
  `POST /fights/{id}/ack` clears it. Client: `IServerClient.CommitFightAsync`/
  `GetPendingFightAsync`/`AcknowledgeFightAsync`, used by feed fights (see Combat).
  Verified end to end against real Postgres via `tools/run-server-dev.sh`. Key file:
  `Server/src/DoomScroller.Server/Fights.cs`.
- Built (server bosses, 059): Boss encounters resolve on `POST /fights` from the boss's
  remaining HP (hourly regen, % of max); `bossState` in the profile JSON holds each
  boss's HP/clock/defeated flag and opened gates. A win respawns the boss at full and
  opens the region's gate; the response carries boss HP before/after, times defeated and
  gate opened. The first win also unlocks the gate's target region (073; response adds
  `regionUnlocked`, `unlockedRegionIds`); the current region doesn't change.
  `POST /regions/gate` only travels (400 if the gate is closed or the target locked).
  `Normalize` backfills the unlock for open gates whose target exists. Profiles without
  region fields get the order-1 region on read/upload/fight. Rewards still roll on the
  client. Static data: `Server/data/regions.json`. Migration `005_fight_extra.sql`.
  Dev-only `/debug/set-boss-hp` and `/debug/defeat-boss` exist only when
  `DEBUG_ENDPOINTS` is true (`docker-compose.yml`; never in the prod compose).
  `Server/src/DoomScroller.Server/Bosses.cs`, tests `BossTests.cs`.
- Built (server ambush grace guard, 072): `PUT /profile` keeps `lifetimeCardsShown`
  from shrinking (missing on a stored profile = 30), clamps `sessionGraceStartedUtc`
  (UTC ticks) between stored and server now, and lets `sessionCardsShown` reset only
  when a new session starts at least `SESSION_GRACE_RESET_MINUTES` (60) after the stored
  one; bad values are replaced with stored ones. New profiles start at 0. Client side is
  071. Tests `AmbushGraceTests.cs`.
- Docker: build context is the repo root (`Server/docker-compose.yml`); the repo-root
  `.dockerignore` is an allowlist (server source, `Server/data/`, CombatCore) so Unity's
  `Library/` isn't sent.
- Production stack (deployed): `Server/docker-compose.prod.yml` (standalone;
  postgres + server + Caddy, only 80/443 published, rotated json-file logs, secrets from
  `Server/.env` and refuses to start without `JWT_SIGNING_KEY`/`POSTGRES_PASSWORD`);
  `Server/Caddyfile` (automatic Let's Encrypt HTTPS for `SERVER_DOMAIN`, account
  `ACME_EMAIL`); `Server/.env.production.example` (placeholders). `Server/Dockerfile` is
  multi-arch (`--platform=$BUILDPLATFORM`, `-a $TARGETARCH`; needs docker buildx) with a
  `VERSION` build arg shown by `/health`. On-box tools: `tools/server-check-env.sh`
  (rejects missing/placeholder secrets, JWT key < 32 chars), `tools/server-backup.sh`
  (cron `pg_dump -Fc` to `/var/backups/doomscroller`, keeps `BACKUP_KEEP_DAYS`, default 7;
  on-box only, no off-box copy), `tools/server-restore.sh <dump>` (stop server,
  `pg_restore --clean --if-exists`, start, check `/health`).
- Deploy: box setup via `tools/server-bootstrap.sh`; deploy/rollback via
  `SSH_OPTS="-i ~/.ssh/doomscroller.pem" tools/deploy-server.sh ubuntu@<ip> [--rollback]`
  (ships committed code; `/health` shows the git sha). Runbook `Server/DEPLOY.md`.
  Nightly on-box `pg_dump`; EBS snapshots optional, not confirmed.
- Live server verified 2026-12-06: `/health` OK with `databaseReachable`, nightly dumps
  present, a deploy changes the `/health` version, the instance comes back after a reboot.
- Gap: `deploy-server.sh --rollback` not yet run on the live box.
- Gap: not yet deployed: 055 (loss/regen) and 059 (bosses) run only on the local dev server.
- Gap: `POST /fights` resolves only Enemy and Boss encounters in `encounters.json`; Ambush,
  missing encounters, dungeon and resource-node fights stay on the device.

## UI kit
- In-house kit (no third-party kits): `Assets/UI/Kit/` (9-sliced generated sprites in
  `Sprites/<shape>/`, Noto Sans/Serif/Mono fonts with `OFL.txt`, prefabs Button, Panel,
  Card, InputField, Header). Generator: menu Doom Scroller > UI Kit > Regenerate
  (`Assets/UI/Kit/Editor/UiKitGenerator.cs`). Theme switching steps in `Assets/UI/Kit/THEMES.md`.
- `UI/UiKit.cs` (`Resources/UI/UiKit.asset`: prefab refs + `activeTheme`), `UI/UiKitTheme.cs`
  (colour tokens, rarity colours, font sizes, corners, sprite set), `UI/UiKitElement.cs`.
  Views build UI at runtime and read the active theme. Themes in `Resources/UI/Themes/`:
  Hearth (active, Miles's pick 2026-12-09; `Sprites/Chamfer/`) and Greybox (old look;
  `Sprites/Square/`). Look values are recorded in `memory/ui-style.md`.
- Applied to: feed card (`FeedCardView`), Profile (`ProfileView`) and its sub-views
  (`EquipSlotView`, `EquipSlotDetailView`, `PotionInventoryView`, `AttributesPanelView`,
  `GearRowFactory` rows), nav bar (`NavBarController`), connection-lost, account screen,
  Village hub and buildings (`Village*View`) and the Wandering Merchant (045; tokens
  villageBackground, merchantBackground, establishmentStrip, stripText, stripCurrentText,
  subtitleText, statusText, buyButton, sellButton, rowLocked). Views style text with
  `StyleText` and buttons with `StyleButton`. Combat playback, combat result and reward
  chest (046; tokens combatBackground, hintText, victory, defeat, playerHpFill,
  enemyHpFill, barOutline, barTrack, chestClosed, chestOpen, goldText). In Hearth the
  player and enemy HP bars are both red on purpose (Miles, 2026-12-10).
  Dungeon run and room pages (`DungeonView`, `DungeonStepPageView`, 047; existing tokens only).
  Resource node (`ResourceEncounterView`) and message board (`Social/MessageBoardView`,
  inside the Tavern) (048; existing tokens, so Greybox drifts slightly there).
  Theme tokens for these: navBar, hpLow, rowSurface, surfaceRaised, slotLocked(Icon),
  captionText, statText, descriptionText. Restyled screens tint rarity from the theme
  (Hearth = ui-style.md palette); `ItemRarityInfo` colours remain in Greybox and unstyled
  screens. HP is shown in red (danger) when low.
  Tests: `UiKitTests`, `UiKitLookAcceptanceTests`, `UiKitPrefabApplyTests`,
  `RemoveUnusedThemesTests`, `UiKitRestyle044Tests`, `UiKitRestyle044ThemeTests`.
- Damage-number pop-ups in `CombatPlaybackView` use theme tokens via `StylePopup`/`PopupKind`
  (049; damageFont, hit/miss/DoT/status sizes and colours). The first UI pass is complete.
- Boss/gate/Crossroads tokens (062): `bossCardFrame`, `bossHpFill`, `gateCardOpen`,
  `gateCardClosed`, `crossroadsLockedRow`, `crossroadsCurrentMarker` (Hearth values in
  `Assets/UI/Kit/THEMES.md`; Greybox = old look). Boss card frame is a caption-panel tint
  only; Miles chose a stronger boss card frame (ui-stylist direct task, in progress).
- Gap: hold-to-commit styling waits until that feature is specced; projectile and hit-flash
  colours in `CombatPlaybackView` are still literals.

## Debug tools (Editor + development builds only)
- In-game Debug panel: `UI/DebugPanelController.cs` self-installs on scene load (no scene
  edit) as a "Debug" button on the root canvas; placeholder UI, all under
  `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. Buttons: "Borderline Odds HP" (sets current
  max HP so a visible fight card drops a win-odds tier after one defeat penalty) and
  "Apply Defeat Penalty"; a result line shows the outcome. Also boss/region buttons (see
  Feed) and a pressure/streak/Ambush-grace line with Reset.
- Logic: `Feed/BorderlineOddsFinder.cs` (plain C#, seeded estimator) and
  `Feed/BorderlineOddsDebugActions.cs`; debug hooks in `FeedController` (visible fight
  cards) and `PlayerHealth` (set current max HP, fires `Changed`). Same actions also
  under Editor menu `DoomScroller/Debug/` (`Editor/BorderlineOddsDebugMenu.cs`).
- Debug changes save like normal play (this is the "debug save"); no extra save fields.
  Manual checks that need setup add a button here.

## Build and test
- EditMode tests in `Assets/Tests/EditMode/` (asmdef `DoomScroller.Tests.EditMode`) and
  Unity-free sim tests in `Assets/Tests/CombatCore/` (`DoomScroller.CombatCore.Tests`),
  run headless with `tools/run-editmode-tests.sh` (suite kept around 500). No PlayMode tests.
- Balance sim (064): `tools/run-balance-sim.sh [--region <id>] [--runs N] [--out <dir>]
  [--loadouts <file>]` runs `Editor/BalanceSim*.cs` in batch mode (exits 2 if the Editor
  is open). Loadouts from `docs/balance/reference-loadouts.json` (built with the
  definition generators, fixed seed). Writes `summary.md` + fights/boss/sessions CSVs to
  `docs/balance/sim/<timestamp>/` (default): win rate, fight seconds, HP lost and badge
  accuracy at 100/80/50/20% HP; boss damage/attempts/key-item kills; engage and skim
  sessions (HP decline, losses and Ambushes per hour, XP/gold per minute, clear time).
  Deterministic per seed. `CombatSimulator.ElapsedSeconds` gives fight length. Test
  `BalanceSimTests`. Sample run `docs/balance/sim/first-run/`.
- Loadouts: `docs/balance/reference-loadouts.json` holds the 050 loadouts (GV entry L1,
  GV exit / Forest entry L13, Forest exit L28); 066 has extra ones in
  `docs/balance/sim/loadouts-066.json`.
- Gap: the sim's session table has no materials/min column and doesn't count Resource/
  Dungeon gold and XP; `docs/balance/sim/first-run/` used the old too-strong loadouts.
- Server xUnit tests (`Server/tests/DoomScroller.Server.Tests`, 55 tests):
  `tools/run-server-tests.sh` runs them on in-memory stores (the 14 Postgres tests skip);
  `--postgres` runs all of them against a throwaway `ds_test_<guid>` database on the
  compose Postgres (needs Docker, reads `Server/.env`; migrated, then dropped), covering
  JSONB round-trip, stale revision 409, unique keys, fight-commit atomicity and ack.
  `Server/Directory.Build.props` gives each project its own obj/bin.
- Server deploy scripts: EditMode `ServerDeployScriptsQaTests` (17 tests) cover
  check-env rejections, deploy dirty-tree refusal, backup rotation, restore input and
  prod compose/env secrets. Its shellcheck test is inconclusive without a local
  shellcheck; the scripts are shellcheck-clean via `docker run --rm -v "$PWD:/mnt:ro"
  -w /mnt koalaman/shellcheck:stable tools/server-*.sh tools/deploy-server.sh`.
- Production stack verified locally (`SERVER_DOMAIN=localhost`, Caddy internal CA, `/health`
  over https; DB and server port not reachable from the host); arm64 image build
  (`docker buildx build --platform linux/arm64 -f Server/Dockerfile .`) verified.
- Gap: server-slice device checks not yet run by Miles: fresh install, reinstall keeps
  progress, force-quit mid-fight replays the same fight once, server stopped → overlay →
  Retry, device clock change doesn't affect regen.
- iOS-only command-line build, run on the Mac. `tools/build-ios.sh [--release]
  [--server-url <url>]` runs `Editor/BuildScript.cs` in batch mode and exports the Xcode
  project to `Builds/iOS/` (IL2CPP, ARM64; `--server-url` bakes a temporary
  `Resources/ServerSettings.asset`, default `http://localhost:8088`). Dev builds allow
  plain http (LAN dev server). `--release` requires `--server-url https://…` (exits 64
  otherwise); `BuildScript.ValidateServerUrl` enforces the same in `BuildIosRelease` so
  an Editor-menu release can't bypass it. Production: `tools/build-ios.sh --release
  --server-url https://api.fealtygames.net`. Bundle id `com.fealtygames.doomscroller`,
  build number stamped from UTC time per export, placeholder icon
  `Assets/Art/Icons/AppIcon.png`, `ITSAppUsesNonExemptEncryption = NO`.
  `tools/build-ios-xcode.sh dev|testflight [teamId]` (env `APPLE_TEAM_ID`) builds a
  dev-signed app or archives an .ipa into `Builds/iOS-out/`. Dev build and a prod
  TestFlight build verified on an iPhone (offline overlay, progress kept across force-quit).
- Offline browser demo (itch.io): `tools/build-webgl.sh
  [--development]` runs `BuildScript.BuildWebGL` / `BuildWebGLDev` headless →
  `Builds/WebGL/` + `Builds/WebGL.zip` (git-ignored). Template
  `Assets/WebGLTemplates/DoomScrollerFit` fits the 9:16 canvas to the window; Gzip +
  decompression fallback, data caching, no threads. Release build has no Debug panel.
  Online by default like iOS: `--release --server-url <https>` writes a temp
  `Resources/ServerSettings.asset` for the build only (`--release` without https and
  `--offline` with a URL exit 64); `--offline` adds `DOOMSCROLLER_OFFLINE` for that build
  only (browser-storage saves). `UnityWebRequestTransport` polls per frame (`Task.Yield`)
  and aborts after timeout+2 s, so it works on WebGL's single thread. Unity edits
  `ProjectSettings.asset`/`UnityConnectSettings.asset` during WebGL builds: revert them. itch.io upload steps in the script header; README has a
  "Play in your browser" section (itch link placeholder). Build, local serve, itch play
  and phone touch verified by Miles; the merged build still runs offline and the iOS dev
  build still signs in to the live server.
- Gap: the online web build isn't verified on itch.io yet (manual, after the 038–040 deploy).
- `ResourcesNamingTests` guards asset names, GUIDs, identity fields and dangling GUID
  references in authored content (`Resources/**/*.asset`, scenes, prefabs).
- Gap: `Assets/Settings/Renderer2D.asset` holds 7 dangling URP probe-volume debug GUIDs
  (pre-existing, outside the naming test's scope); needs a project-settings clean-up task.
