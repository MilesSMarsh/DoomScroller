# 01-producer

## Prompt

Request from Miles: I am able to drag the screen to see the rewards screen during a fight and after a defeated fight even though it snaps back to the fight screen I shouldnt be able to do that

Write ONE small task spec in docs/tasks/ (follow docs/tasks/README.md), Must scope only. Report in the five-line format from CLAUDE.md. Then end with exactly two lines:
SPEC: <repo-relative path of the spec>
AGENT: <backend-engineer | content-designer | gameplay-engineer | release-engineer | ui-engineer | ui-stylist>

## Report

1. I wrote spec 020 for the ui-engineer. The cause is in `CombatResolutionView`: while you drag, the screen follows your finger with no limit, and the reward-page lock is only checked when you let go. That's why it snaps back. The fix is to stop the screen moving past the pages you're allowed to reach, with EditMode tests and a manual check for you in Play.
2. Files touched: `docs/tasks/020-lock-fight-reward-swipe.md` (new).
3. Tests: n/a, this was spec work only.
4. Not done: the dungeon's sideways paging is out of scope, since you didn't report a problem there. Specs 009 and 017 will edit the same file later, so the spec keeps this change limited to the drag code.
5. Questions for Miles: none.

SPEC: docs/tasks/020-lock-fight-reward-swipe.md
AGENT: ui-engineer
