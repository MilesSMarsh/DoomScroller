# 02-qa-tester

## Prompt

Verify docs/tasks/023-debug-borderline-odds-hp.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Five-line report:

1. Added 15 EditMode tests in `BorderlineOddsDebugTests.cs`: the finder checked against a brute-force reading of the spec, penalty arithmetic, and the debug HP setter's clamp, save round-trip, Inn heal and regen. Criteria 1 and 2 are covered. The Editor menu items (3, 4) and the no-asset-change/asmdef checks (5) are verified by reading the code only, not by a test.
2. Files touched: `Assets/Tests/EditMode/BorderlineOddsDebugTests.cs` and its `.meta`. No game code or content changed.
3. Test result (Unity MCP, Editor open): full EditMode suite 428 passed, 0 failed, 0 skipped. Finder/debug subset 19 passed. SampleScene is still the open scene and not dirty.
4. Left undone (manual, Miles): the two Play Mode checks in criterion 6 (borderline HP → badge drops after Apply Defeat Penalty, then the optional lose-a-card check). Save persistence is verified by reading the code, since `ProfileController` subscribes `Health.Changed` to `Save`.
5. Question for Miles: none new; the existing menu-item-vs-dev-panel question is still open in the spec notes.

RESULT: PASS
