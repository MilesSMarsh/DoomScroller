# 04-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Tests added: none this run. The untracked `ServerSliceGapTests.cs` (EditMode) and `SliceGapTests.cs` (server) already cover the gaps I checked, and existing suites cover the rest of 011–017. Not every criterion was audited line by line.
2. Files touched: none by me. `tools/run-server-tests.sh` has a bug: under the `--user` flag it runs zero tests and still exits 0.
3. Result: server 41/41 passed (run as root in the SDK container). EditMode NOT RUN: Unity rejects every `run_tests` call with "Editor is in or entering Play Mode", and I have no tool to stop Play Mode. The headless script exits 2 because the Editor has the project open. SampleScene is still the open scene, not dirty.
4. Undone: EditMode suite; server tests don't touch real Postgres (in-memory stores, schema checked as SQL text); 014 feed scroll position stays manual.
5. Manual checks for Miles: fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight; server stopped → overlay → Retry; device clock change doesn't affect regen. Question for Miles: please stop Play Mode in the Editor (a modal may be open) and I'll rerun EditMode.

RESULT: FAIL
