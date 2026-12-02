# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/018-qa-server-slice.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

I'm leaving the Editor in Play Mode. Stopping it would end a session you may be using, and you didn't ask me to. I'm also leaving the spec Status at `in-progress` and not ticking criteria, because the EditMode run is incomplete.

- **Changed:** No code or tests added. I audited the existing tests against the acceptance criteria of 011, 012, 013, 016 and 017, and found no testable criterion without a test. Spec 018 is not marked `review`.
- **Files touched:** None.
- **Tests:** Server `tools/run-server-tests.sh` passed, 34 of 34 (ran in Docker). EditMode did not run: Unity MCP refused ("Editor in or entering Play Mode"). `SampleScene` is still the active scene.
- **Gap:** The server tests use `InMemory*Store`, not Postgres, so the `JSONB` storage, the fight-record transaction, the unique (player, fight id) constraint and the revision check are untested against a real database. I did not add Postgres tests: I'm the gameplay engineer, and Server test code is outside my write scope. Fixing this needs a qa-tester or backend-engineer task.
- **Manual checklist for Miles:**
  - Fresh install: starts a new profile and saves it.
  - Delete the app and reinstall: gold, gear and HP come back.
  - Lose a fight and force-quit during the replay: the same fight replays and HP drops once. Win with a Revive carried: the Revive is kept.
  - Stop the server mid-play: the connection-lost overlay appears, and Retry resends the same fight and resumes.
  - Change the device clock forward and back an hour: regen is unchanged.
- **Question for Miles:** Stop Play Mode so I can run EditMode via MCP, or should I run the headless script after you close the Editor? Should the Postgres-backed server tests go in a separate task?
