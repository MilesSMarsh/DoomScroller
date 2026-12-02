# 02-qa-tester

## Prompt

Verify docs/tasks/012-server-profile-storage.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Added 15 EditMode tests in `Assets/Tests/EditMode/ServerProfileQaTests.cs` (plus its `.meta`) covering the client `LoadProfileAsync`/`SaveProfileAsync` criteria, the two-device 409 case, and the fixture SaveData load/round-trip.
Files touched: that one new test file and its `.meta`; no game code changed.
Result: EditMode full suite 380/380 passed (Unity MCP run; the headless script exited 2 because the Editor has the project open). Server xUnit suite 22/22 passed (Docker). SampleScene is still the active scene.
Failures: none. Uncovered in this QA pass: nothing beyond the criteria above; the server-side criteria already had tests in `ProfileTests.cs`.
Manual for Miles: none. Note that `SampleScene` was open and clean after the run.

RESULT: PASS
