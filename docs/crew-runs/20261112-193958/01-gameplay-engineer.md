# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/008-unity-free-combat-library.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** The code was already in place from the earlier run, so I only verified it. CombatCore is a Unity-free assembly with `FightInput`/`FightResult`, `FightInputBuilder` adapts the callers to it, and manual casting and the Revive dialog are gone. Spec Status is now `review`.
2. **Files touched:** only `docs/tasks/008-unity-free-combat-library.md` (Status line).
3. **Tests:** 310 passed, 0 failed, run through Unity MCP since the Editor is open. `SampleScene` is still the active scene.
4. **Undone:** the manual check stays unticked. Miles reported no Revive prompt after losing a fight, but the prompt was removed on purpose (Q5). The Revive now fires on its own inside the sim, and only if a Revive potion is carried and `AutoConsumeRevivePotions` is on (`FightInputBuilder.cs:68-76`). I didn't play-test, so I can't say whether the Revive fires in that fight. The playback shows "REVIVED!" at the revive beat.
5. **Question for Miles:** was `AutoConsumeRevivePotions` on, and did you carry a Revive potion in that fight? If both were true and the Revive still didn't fire, send it back to me as a bug.
