# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/008-unity-free-combat-library.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

I haven't edited anything. The spec says to show you a file plan and wait for your go-ahead, so this is the plan.

**Plan (spec 008)**

- **Created, `Assets/Scripts/CombatCore/`** (all with `.meta` files):
  - `DoomScroller.CombatCore.asmdef`, with `noEngineReferences: true`.
  - `FightInput.cs`, `FightResult.cs` and the plain `[Serializable]` data types they use: player side, enemy side, ability, effect, passive, Revive.
  - `CombatSimulator.cs`, `CombatBeat.cs` and the enums it needs, such as `CombatActor`, `StatusEffectType` and `DamageType`. These are moved or ported, not duplicated.
  - Stats the sim needs are precomputed by the adapter, so the sim takes plain numbers.
  - `Mathf` calls become `Math` calls. Rounding uses `Math.Round(x, MidpointRounding.ToEven)` so results stay identical.
  - Code stays at C# 9 / .NET Standard 2.1.
  - The Revive fires inside the sim, once per fight, and the sim resolves the whole fight in one call.
- **Created, `Combat/FightInputBuilder.cs`:** builds `FightInput` from `PlayerLoadout`, `PlayerAttributes`, `EncounterData`/`DungeonStep` and start HP. It also takes over the `Estimate*` helpers that currently live on `CombatSimulator` and read the loadout.
- **Changed:**
  - `Combat/CombatResolver.cs` and `Combat/WinOddsEstimator.cs` switch to the adapter and the new sim.
  - `Combat/CombatPlaybackView.cs` drops the manual ability buttons and the Revive dialog, and steps the sim with no player input.
  - Callers are switched to the adapter: `Encounters/CombatResolutionView.cs`, `DungeonStepPageView.cs` and `ResourceEncounterView.cs`, and possibly `FeedController`/`FeedCardView`.
  - `DoomScroller.asmdef` and `DoomScroller.Tests.EditMode.asmdef` get the CombatCore reference.
  - `GameSettings`, `SaveData`, `ProfileView` and `ProfileController` lose `ManualAbilityCasting` and its toggle. Old saves still load because `JsonUtility` skips unknown fields.
  - `WeaponAbilityData` and `StatusEffectData` change only if they carry Unity types. Otherwise I reuse them, or mirror them in CombatCore.
- **Deleted:** `Combat/CombatBeat.cs` (moved), `CastManualAbility`, `AdvanceManualCooldowns`, `GetManualAbilityStates` and `ManualAbilityState`.
- **Tests:**
  - New `CombatCoreTests`: same input and seed gives an identical result twice, and `FightInput`/`FightResult` round-trip through `JsonUtility`.
  - Existing tests (`TestFixtures`, `AbilityEffectTests`, `AttackRateAndCooldownTests`, `CombatEdgeCaseTests`, `WeaponDamageTests`, `WinOddsEstimatorTests`, `FeedBadgeCoverageTests`, `StoneSwordIntegrationTests`) get only constructor and namespace updates.

**Questions for Miles**
1. **Test assembly:** is a new `DoomScroller.CombatCore.Tests` assembly acceptable, or should the new tests go in the existing EditMode assembly?
2. **Step-by-step playback:** until 009 lands, `CombatPlaybackView` still steps the sim. I'd keep a `Step`/`RunForDuration` API on the core sim next to the one-call `Resolve(FightInput)`. Is that OK?

Reply with a go-ahead (or changes) and I'll build it. The spec Status stays `in-progress`.
