# 04-qa-tester

## Prompt

Verify docs/tasks/014-connection-lost-screen.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **What changed:** Added 10 EditMode tests for task 014 covering `ProfileSync.HasPendingSave`, end-to-end overlay flows for startup-load and save failures against a scripted server, a no-op retry when Hidden, and source wiring of the view and ProfileController. No game code touched.
2. **Files touched:** `Assets/Tests/EditMode/ConnectionLostAcceptanceTests.cs` and its `.meta` (new). Ran via Unity MCP because the Editor had the project open. Task spec not edited.
3. **Test result:** Full EditMode suite: 572 passed, 0 failed, 0 skipped. The 10 new tests are included and pass. SampleScene is still the open, clean scene.
4. **Left undone (manual, Miles):** `- [ ] (manual, Miles)` Stop the dev server mid-session, confirm the overlay appears on the next save, restart, tap Retry, confirm it hides and play continues. Also check the feed keeps its scroll position after Retry succeeds, which EditMode can't cover.
5. **Questions for Miles:** `ConnectionLostView` hardcodes its colour and font, the same way `ProfileView` does, because `memory/ui-style.md` has no shared style components yet. I treated that as meeting "greybox" and did not fail the criterion. Also, a save-failure retry reloads the server revision and then sends the local state, so it could overwrite changes made from another device in the meantime. Is that acceptable for now?

RESULT: PASS
