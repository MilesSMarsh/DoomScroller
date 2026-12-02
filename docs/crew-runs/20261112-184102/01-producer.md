# 01-producer

## Prompt

Request from Miles: Some loot tables still give weapons called Right hand or lefthand, which I do not want I want named weapons. Also the starter sword is equipped into the helmet slot when fresh save starts.

Write ONE small task spec in docs/tasks/ (follow docs/tasks/README.md), Must scope only. Report in the five-line format from CLAUDE.md. Then end with exactly two lines:
SPEC: <repo-relative path of the spec>
AGENT: <backend-engineer | content-designer | gameplay-engineer | release-engineer | ui-engineer | ui-stylist>

## Report

1. I wrote task spec 019 for gameplay-engineer (size S) covering both bugs. The "Right Hand" names come from loot tables that have nothing authored in them. Those tables fall back to a generic generator that names gear after its slot (e.g. "Plain RightHand"), and weapons get a type name like "Plain Melee". It affects all 6 dungeons and the Rogue Slime, and the Market and Wandering Merchant shields and armour too. The fix makes them roll from your named weapon and gear catalogs instead. The starter sword is never given a hand slot, so it defaults to the first slot, which is the helmet. Every named weapon from loot has the same bug. The fix puts weapons in the right hand and stops anything from being equipped to a slot it can't go in.
2. Files touched: `docs/tasks/019-named-drops-and-starter-hand.md`
3. Tests: none run (spec only).
4. Not included: giving those empty loot tables their own chosen drops. That would be a later content-designer task if you want each encounter to have specific loot.
5. Question: on old saves, a sword already sitting in the helmet slot stays there until it's re-equipped. Should loading a save move it into a hand, or is fixing new saves enough?

SPEC: docs/tasks/019-named-drops-and-starter-hand.md
AGENT: gameplay-engineer
