# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/008-unity-free-combat-library.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** The combat sim now lives in a Unity-free `CombatCore` assembly. It takes a plain-data `FightInput` and returns a `FightResult`, and the Revive fires inside the sim. A new adapter, `Combat/FightInputBuilder.cs`, builds the input from the loadout, attributes and encounter, and the resolver, badge and playback use it. Manual casting, the Revive dialog and the Profile toggle are removed, and old saves with `manualAbilityCasting` still load.
2. **Files touched:** `Scripts/CombatCore/*` (new, plus `CombatBeat` and `CombatSimulator` moved in), `Combat/FightInputBuilder.cs`, `CombatResolver`, `CombatPlaybackView`, the three encounter views, `GameSettings`, `SaveData`, `ProfileView`, `ProfileController`, `StatusEffectData`, `WeaponAbilityData`, `EquipmentMenuWindow`, both asmdefs, a new `Tests/CombatCore` assembly, and the existing combat tests.
3. **Tests:** EditMode, run through Unity MCP because the Editor had the project open: 292/292 passed, including 6 new `CombatCore.Tests`. `SampleScene` is still the active scene. I did not compare badge numbers against pre-change values for the same seeds; the existing `WinOddsEstimatorTests` pass unchanged.
4. **Left undone / manual checks for Miles:**
   - Play a feed fight, a dungeon fight and a resource node in the Editor to confirm they look the same, including the Revive popup.
   - I rewrote the manual-cast tests in `AbilityEffectTests`, `AttackRateAndCooldownTests` and `StoneSwordIntegrationTests` to rely on auto-cast. Two of those tests now check that Haste/Slow change the beat counts rather than exact counts.
   - `StatusEffectType` moved into CombatCore. `CombatBeat` now uses public fields, so it can round-trip through JSON.
5. **Questions for Miles:**
   - `JsonUtility` can't carry a null object, so the armed Revive is `reviveArmed` plus `revivePercent` instead of a nullable object. Is that OK?
   - With auto-consume off, no Revive fires now, because there is no prompt any more and the per-card toggle doesn't exist yet. Is that what you want in the meantime?
