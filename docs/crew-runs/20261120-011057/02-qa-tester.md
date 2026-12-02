# 02-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Tests added:** none. I mapped every testable criterion of 011, 012, 013, 016 and 017 to an existing test (EditMode and server) and found no uncovered ones. Files touched: none.
2. **Result (actual runs):** EditMode via Unity MCP 610/610 passed. Server with `--postgres` against Docker 55/55 passed. SampleScene is the active scene and not dirty.
3. **Weak spots, not failures:** the 017 checks in the untracked `ServerSliceGapTests.cs` are source-text and reflection based. Device flows in 011–013 and 016–017 have no automated coverage.
4. **Manual checks for Miles:** `- [ ]` fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight with HP dropped once; server stopped → overlay → Retry; device clock change doesn't affect regen.
5. **Questions for Miles:** none.

RESULT: PASS
