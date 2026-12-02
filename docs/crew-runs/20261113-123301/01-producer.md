# 01-producer

## Prompt

Request from Miles: Get the next few tasks ready on the dashboard

Write ONE small task spec in docs/tasks/ (follow docs/tasks/README.md), Must scope only. Report in the five-line format from CLAUDE.md. Then end with exactly two lines:
SPEC: <repo-relative path of the spec>
AGENT: <backend-engineer | content-designer | gameplay-engineer | release-engineer | ui-engineer | ui-stylist>

## Report

1. I wrote spec 022. The feed's win-odds badges will update whenever current max HP changes (a loss, a regen tick, the Inn, a potion or a Constitution point). Right now they only update when the loadout changes. This closes a gap in Must item 4, and nothing in the server work blocks it.
2. Files touched: `docs/tasks/022-odds-refresh-on-hp-change.md` (new).
3. Tests: n/a, this is a spec only. The spec requires new EditMode tests plus one manual check for you in the Editor.
4. Left undone: this is the only spec I wrote. 013, 014, 016, 017 and 018 are still blocked until the approved tasks 009, 012 and 015 are merged and moved to `done/`. The economy table (Must item 2) has no spec yet; its owner would be the economy-balance-analyst, so I left it out of this builder-only request.
5. Questions for Miles: none.

SPEC: docs/tasks/022-odds-refresh-on-hp-change.md
AGENT: gameplay-engineer
