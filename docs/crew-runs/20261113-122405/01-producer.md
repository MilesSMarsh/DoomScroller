# 01-producer

## Prompt

Request from Miles: next set of tasks

Write ONE small task spec in docs/tasks/ (follow docs/tasks/README.md), Must scope only. Report in the five-line format from CLAUDE.md. Then end with exactly two lines:
SPEC: <repo-relative path of the spec>
AGENT: <backend-engineer | content-designer | gameplay-engineer | release-engineer | ui-engineer | ui-stylist>

## Report

1. I wrote spec 021 (size S) for a one-command Android development build, which is the next step in Must item 1. The server tasks 012–018 are either waiting for you to merge 009, 012 and 015, or blocked behind those merges.
2. Files touched: `docs/tasks/021-cli-android-dev-build.md` (new).
3. Tests: n/a. I only wrote the spec.
4. Left out on purpose: the iOS build, a signed release build and a way to point the build at a real server address. The engineer will also need to switch Android to the IL2CPP build backend: right now the project targets 64-bit phones with a backend that can't build for them.
5. Question for Miles: a phone build will try to reach the server at `localhost:8088`, which won't work from a phone. Should I leave that for a follow-up task, or should this build take a server address?

SPEC: docs/tasks/021-cli-android-dev-build.md
AGENT: release-engineer
