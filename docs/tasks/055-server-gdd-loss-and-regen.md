# 055 — Server: GDD defeat penalty and regen rate

**Owner:** backend-engineer
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#combat (Loss, Regeneration)
**Depends on:** none

## Goal
A loss costs 10% of true max HP and max HP recovers 1% of true max every 36 seconds, as
the GDD says, so eight losses reach the floor and each loss heals in six minutes.

## Acceptance criteria
- [ ] `ProfileService.DefeatPenaltyFraction` = 0.10 of true max, additive (100% → 90% →
      … → 20%); at the 20% floor a loss changes nothing. Used by `POST /fights`.
- [ ] Regen = 1% of `healthTrueMax` per 36 s (`ProfileOptions` becomes percent per
      interval, not flat HP), capped at true max, measured on server time; `LastRegen`
      advances by whole intervals only, so partial intervals aren't lost.
- [ ] Full recovery from the floor takes 48 min (±1 interval) for true max 100, 137
      and 1000 (server test with a fake `TimeProvider`).
- [ ] Server tests: penalty sequence to the floor in eight losses; loss at floor is free;
      regen math above; existing fight/profile tests updated. `tools/run-server-tests.sh`
      passes.
- [ ] No deploy in this task (Miles decides when the server ships).

## Context
- Memory: memory/systems.md (Health, loss and regen; Server move)
- May read: `Server/src/DoomScroller.Server/Profile.cs`, `Fights.cs`, `Program.cs`,
  `Server/tests/`
- May write: `Server/src/DoomScroller.Server/`, `Server/tests/`

## Out of scope
- Client mirror and reward scaling (056), Inn 2×/3× offline multiplier, deploy.

## Notes
- Parallel: no Unity; runs alongside any Unity agent.
- Merge together with 056 so client and server agree on the numbers.
- Approved for merge (Miles, 2026-12-10).
