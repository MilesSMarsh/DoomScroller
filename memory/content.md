# Content Data

How authored data is structured and where it lives. All content is ScriptableObject
assets under `Assets/Resources/`, loaded by folder with `Resources.LoadAll` (path is a
`const` in the loading class) — add content by adding assets, never by hardcoding a
catalog. Create assets with the `DoomScroller/...` Create menu or the editor windows
below; every asset needs its `.meta`. Scripts are in `Assets/Scripts/`.

| Type (script) | Folder | Count | Naming | Loaded by |
|---|---|---|---|---|
| `EncounterData` (`Feed/EncounterData.cs`) | `Encounters/` | 57 | `<Type>_<Name>` | `FeedController` |
| `WeaponDefinition` (`Inventory/WeaponDefinition.cs`) | `WeaponDefinitions/` | 24 | weapon name | `WeaponGenerator`, `SaveData` |
| `AbilityDefinition` (`Inventory/AbilityDefinition.cs`) | `Abilities/` | 20 | `Ability_*` | `WeaponGenerator` |
| `PassiveDefinition` (`Inventory/PassiveDefinition.cs`) | `Abilities/` | 18 | `Passive_*` | `WeaponGenerator` |
| `MaterialDefinition` (`Inventory/MaterialDefinition.cs`) | `MaterialDefinitions/` | 22 | material name | `MarketGenerator`, `PlayerLoadout`, `SaveData` |
| `RecipeDefinition` (`Inventory/RecipeDefinition.cs`) | `RecipeDefinitions/` | 42 | `Recipe_<Output>` | `RecipeCatalog` |
| `EquipmentDefinition` (`Inventory/EquipmentDefinition.cs`) | `EquipmentDefinitions/` | 12 | item name | `SaveData` |
| `ItemData` (`Inventory/ItemData.cs`, static items e.g. potions) | `Items/` | 2 | `Potion_<Effect>` | `SaveData` |
| `WeaponUpgradeConfig` (single) | `WeaponUpgradeConfig.asset` | 1 | | `WeaponUpgrader` |

## EncounterData
One asset per feed card. Current mix: Enemy 22, Resource 14, Dungeon 6, Ambush 5,
Treasure 3, Tavern 1, Landing 1, WanderingMerchant 1, Boss 2, RegionGate 2. `EncounterType` is serialized by
ordinal — append new values only (Boss, RegionGate were last appended). Boss and gate
fields are listed in `memory/systems.md` (Encounters). Key fields: `title`, `type`, `artwork`,
`foregroundArt`, `cardColor`, `description`, `baseXpReward`, `goldReward`, `lootTable`
(`percentByRarity[5]` — all-zero always rolls Plain; min/max item count; optional
`weapons` / `equipment` / `materials` lists to pick from, else a generic roll), enemy stats `enemyHealth` /
`enemyAttackDamage` / `enemyAttackSpeed`, `damageTypeModifiers` (per-`DamageType`
multipliers), `dungeonRooms` (`DungeonRoomData[]`: Fight/Rest/Treasure, Dungeon only),
`resourceTimerSeconds`, `resourceWeaknesses`, `resourceThresholds` (damage required →
material, rarity, amount; Resource only). Enemies are not separate assets — an enemy is
an Enemy/Ambush encounter, or a Fight room inside a dungeon. Landing is shown once at
first open and never drawn by the shuffle bag. Id = asset name (`EncounterData.Id`). Fight-type
encounters' combat stats are exported to `Server/data/encounters.json` (menu
DoomScroller > Export Encounter Data); re-export after editing enemy stats or adding a
fight encounter, or the stale-data EditMode test fails. Enemy cards carry a one-sentence
`description` (e.g. `Enemy_Wolf` "A lean grey wolf, hungry and hunting alone.").
Gold and most loot bands on region cards follow `docs/balance/economy-table.md`; XP is
still the pre-halving scale and some GV loot counts are off (067 applies
`docs/balance/region-economy.md` R1–R12); combat stats are in-range placeholders for 066. `difficultyTier` (Easy/Base/Stretch, default
Base) is set on every fight card: Stretch = `Enemy_WidowSpider`, `Enemy_StonehornRam`,
`Ambush_HighwayCutthroat` (Green Valley), `Enemy_HollowCrownRevenant`,
`Enemy_LichenGolem`, `Enemy_ElderbarkTreant` (Forest), with better rarity odds; Easy =
`Enemy_Wolf`, `GriskGoblin`, `RogueSlime`, `DewdropSlime` (GV), `Enemy_RustboundGolem`,
`BonewroughtSentinel`, `BrindlePanther` (Forest). Ambush cards keep very low draw
weight. Region card lists: `Server/data/regions.json` (exported from the region assets).
Forest cards follow the brief's Forest row (tree people, golems, large predators,
skeletons). Cards in no region (Frost/Ember/Cinder/Sulfur/Sunken) keep placeholder
rewards; `Enemy_Frostfang` has an all-zero `percentByRarity` (rolls Plain).

Rarity tiers (`ItemRarity`, lowest to highest): Plain, Tempered, Runed, Relic, Exalted —
serialized by ordinal. Display names follow `memory/narrative.md`; some asset ids keep
older names (`Enemy_Wolf` = "Grey Wolf", `Enemy_Frostfang` = "Frostfang Direwolf",
`Enemy_FrostTouchedWraith` = "Frostbound Wraith", `Resource_FrozenCache` = "Frozen Ice
Shelf"). Saves find weapons by `weaponName`, so a renamed weapon needs an entry in
`ItemSnapshot.FormerWeaponNames` (`SaveData.cs`; "Wooden Sword" maps to the starter).

## Weapons, abilities, equipment
Weapons and equipment were re-authored by the content pipeline (`tools/content-pipeline/`,
run `20261110-021519`), themed to Green Valley or Forest; the region JSON is
`docs/content/regions/Region_GreenValley.json`. Weapon titles show the rolled rarity
first ("Tempered Hallow Wood Sword", `WeaponGenerator.TitleFor`); `weaponName` holds
the name only.
A `WeaponDefinition` has `weaponName`, `weaponType` (Melee 8 / Ranged 8 / Magic 8),
`damageType`, `isTwoHanded`, `attackSpeed`, `statsByRarity[5]` (base damage + attribute
scaling), and *pools* `possibleAbilities` / `possiblePassives`. Generation rolls a
rarity-sized subset each time; never a fixed final list. `HallowWoodSword` is the new-game
starter (referenced by `ProfileController.starterWeaponDefinition` in SampleScene;
a GUID reference, so renaming it inside Unity is safe; deleting it or renaming outside
Unity breaks the starter, and `StarterWeaponTests` load it by path). Abilities and passives list
`allowedWeaponTypes`. `EquipmentDefinition` has category (Armor/Shield/Talisman), slot,
`powerByRarity[5]` and a passive pool: 2 each of Head, Chest, Legs, Boots, shield
(LeftHand) and talisman (Talisman1).

## Potions (`ItemData`)
`category` Potion, `potionEffect` (Revive / MaxHealthRestore), `potionAmount`, unique
`itemId` (save re-links by it), `title`, `goldValue`, `rarity`, `itemColor`.
`Potion_Revive` "Revive Draught" (`potion_revive`, 30 = revive HP %, decided) and
`Potion_Restoration` "Restoration Potion" (`potion_restoration`, 25 HP), both Plain,
no icon. Restoration 25 and gold values 40 / 20 are placeholders pending the economy
table. Both are referenced (3 each) by `ProfileController.startingInventory`;
`PotionItemDataTests` load them by folder and expect exactly these two.

## Recipes and materials
`RecipeDefinition`: `recipeId`, `outputKind` (FixedItem / Weapon / Equipment / Material;
now 25 Weapon, 14 Equipment, 3 Material — Rope, SilverIngot, SteelIngot), output ref,
`outputRarity`, `goldCost`, `ingredients` (material + count), `prerequisiteRecipes`
(the recipe tree). `MaterialDefinition`: name, icon, colour, `goldValue`, `bossDrop` (key item: boss-only, never sold or stocked).
Key-item recipes (Relic, named `Recipe_<Output>Relic`, prerequisite = the item's base
recipe): Roc Pinion → `MeadowlarkShortbowRelic` (90 g), `HedgerowCharmRelic` (85 g);
Golem Core → `GolembreakerMaulRelic` (110 g), `HeartsapPendantRelic` (105 g).
GDD gear bands (Roc Pinion for Runed, Golem Core for Relic, no Exalted in GV/Forest) are
not yet in the recipes or loot tables (067).

## Editor tools
- `Assets/Editor/EncounterCreatorWindow.cs` — author encounters.
- `Assets/Editor/EquipmentMenuWindow.cs` — author weapons, equipment, abilities.

## Known content issues
None. Every file under `Resources/` follows its folder's naming convention, no spaces
(`ResourcesNamingTests` enforces the renamed set).

## Not yet defined
World/raid bosses, Events cards, keeper dialogue and first-session card ordering have
no data format yet. Tone and naming come from
`memory/narrative.md` once Miles writes it.
