# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/018-qa-server-slice.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

Nothing built: spec 018 is a qa-tester spec, and the one open item is outside what I write as gameplay engineer.

1. **Changed:** no files touched. All four acceptance criteria are already ticked, and the Status is still `in-progress`. I didn't change either.
2. **Open item:** Miles answered "yes" to adding a Postgres-backed server test run against the local Docker Postgres. That is server test code, which belongs to `backend-engineer` or `qa-tester`, not to me.
3. **Tests:** I didn't run any, since I changed nothing. The spec notes 41/41 server tests passing.
4. **Left undone:** the Postgres-backed run. Until it exists, the single transaction in 016 and the JSONB and unique keys are unverified at runtime. The manual playtest checklist is not in the spec. The spec asks for it in the report, so the qa-tester's report should carry it.
5. **Question for Miles:** should I route the Postgres-backed test run to `backend-engineer`, or to `qa-tester` (which may write the `Server/` test project)? I'd suggest `backend-engineer`, since it needs Docker and Postgres setup.
