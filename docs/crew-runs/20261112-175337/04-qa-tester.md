# 04-qa-tester

## Prompt

Verify docs/tasks/011-dev-player-identity.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added `PlayerIdentityGapTests` (5 tests) for criteria the existing `ServerClientTests`/`ServerClientContractTests` and `AuthTests` don't cover: empty install id, install id kept across a failed sign-in, empty token, null body, and a stored token reused without a second sign-in. The other automated criteria were already covered by existing tests.
2. Files: `Assets/Tests/EditMode/PlayerIdentityGapTests.cs` and its `.meta` (new).
3. Tests: server suite 11/11 pass (`tools/run-server-tests.sh`). EditMode: 0 run. The Editor is in Play Mode, so `run_tests` refuses, and it failed on three attempts. The 5 new tests and the existing EditMode suite are unverified. Scene is still SampleScene.
4. Undone: rerun EditMode after Play Mode stops. Manual check is still open (Miles's last log showed only `/health` requests, no sign-in). `ServerSettings` has no asset under Resources, so the base URL default is hardcoded in the class field.
5. Questions for Miles: Is Play Mode your manual check in progress? If not, please stop it and I'll rerun the EditMode suite.

RESULT: FAIL
