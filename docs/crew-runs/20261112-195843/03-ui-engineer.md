# 03-ui-engineer

## Prompt

QA found failures on docs/tasks/020-lock-fight-reward-swipe.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

Five lines, then the result line.

1. **Tests added:** `CombatResolutionPagerTests` (15 tests) drives the real `OnBeginDrag`/`OnDrag`/`OnEndDrag` on a bare view for criteria 1–3: locked fight and defeat don't move, victory follows and snaps at 80 px, Treasure pins both ways. The existing `CombatResolutionDragClampTests` already covers criterion 4 and I left it untouched.
2. **Files touched:** `Assets/Tests/EditMode/CombatResolutionPagerTests.cs` and its `.meta` (new). No game code changed.
3. **Test result: not run.** Unity was in Play Mode (live `TouchInput` swipe logs), so both `run_tests` attempts failed to initialize with "cannot be used during play mode". I didn't stop Play Mode because someone may be playing. The compile refresh showed no CS errors, but that is not a test run. The headless script exits 2 while the Editor is open. `SampleScene` is still the active scene and not dirty.
4. **Left undone:** full EditMode suite and the new tests need a run once Play Mode is stopped. Spec 020 criterion 5 (Play checks) is manual.
5. **Questions / manual checks for Miles:** (manual, Miles) in Play, drag left during a fight and after a loss, and the screen shouldn't move. (manual, Miles) after a win, swiping to the chest works. (manual, Miles) on an opened Treasure card, dragging right does nothing. Stop Play Mode and I'll rerun the suite.

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** no game code. QA's report has no assertion failures: `CombatResolutionPagerTests` never ran, so there was nothing in `CombatResolutionView` to fix. I haven't reviewed the new tests, so I can't say whether any of them is wrong.
2. **Files:** none touched this round.
3. **Tests:** not run, so RESULT is still unconfirmed. Play Mode is off now, but the Unity MCP test run still fails to start. I tried twice, with timeouts of 15 s and then 60 s, and each failed with "tests did not start within timeout". The console shows the same "cannot be used during play mode" errors from the earlier attempts, and I don't know what is blocking it now. The earlier run, with only my own tests, passed 324/324.
4. **Left undone:** run the full suite, including `CombatResolutionPagerTests` (15 tests), once the Editor can start a test run. A focus-and-retry or an Editor restart may clear it. Then check `SampleScene` is still the open scene (it is for now). Criterion 5 stays manual (Miles, in Play).
5. **Questions:** can you restart the Editor, or close it so `tools/run-editmode-tests.sh` can run headless?
