# 059 — Server: solo boss fights, persistent boss HP, Region Gate unlocks

**Owner:** backend-engineer
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#boss-types (Solo boss: "The server stores each player's remaining boss HP"), #where-combat-runs, #persistence-and-save-rules (Fights)
**Depends on:** 055, 057

## Goal
Solo boss fights resolve on the server like Enemy fights, the boss keeps the damage it
took between attempts and slowly heals, beating it opens its region's Region Gate, and
only the server unlocks the next region when the player enters that gate, so none of it
can be faked from the device.

## Acceptance criteria
- [ ] `Encounters.cs` loads Boss entries and `Server/data/regions.json` (boss id, gate id,
      gate target); `POST /fights` accepts Boss encounters.
- [ ] Per-player boss state in the profile JSONB under a server-owned key (remaining HP,
      last-update server time, times defeated, gate open). Remaining HP regenerates by
      `bossHpRegenPercentPerHour` (placeholder data) of boss max on server time, capped
      at max; regen applied on read and before each fight.
- [ ] A boss fight starts the enemy at its remaining HP (057's start HP), the player at
      current max HP; damage dealt persists on a loss; the usual defeat penalty (055) and
      Revive rules apply. On a win: times defeated +1 and the boss respawns at full HP
      (it stays fightable for its loot).
- [ ] Gate: any win marks that region's gate open, permanently, in the same transaction
      as the `fight_records` row (no max-HP condition; Miles dropped the GDD's 50% rule).
- [ ] Fight response adds: boss HP before and after, boss max HP, times defeated,
      `gateOpened` (true only on the win that first opens it).
- [ ] `POST /regions/gate` `{ gateEncounterId }`: if the gate is open for this player and
      its target region exists, adds the target to `unlockedRegionIds`, sets
      `currentRegionId` to it and returns the region fields; repeat calls are harmless.
      400 with a reason (and profile untouched) when the gate is unknown, not open, or its
      target region doesn't exist yet ("not open yet").
- [ ] The key item is not server-owned: it is loot, rolled on the client with the rest
      of the boss's loot (current authority split).
- [ ] Upload guard: `PUT /profile` can't change boss state, open gates or
      `unlockedRegionIds` (server keeps stored values, like `healthCurrentMax`); a
      `currentRegionId` that isn't unlocked is reset to the order-1 region. New profiles
      start with only the order-1 region unlocked.
- [ ] `POST /fights` for any encounter (Enemy or Boss) outside the player's unlocked
      regions → 400 with a reason, profile untouched. Encounters in no region keep
      today's behaviour.
- [ ] Dev-only `POST /debug/set-boss-hp` and `/debug/defeat-boss` (marks a win and opens
      the gate), enabled only by an env flag that is off in `docker-compose.prod.yml`
      (same pattern as `AUTH_ALLOW_ANONYMOUS`); 404 when off.
- [ ] Server tests: persistence across attempts; regen over a fake clock; respawn at full
      after a win; gate opens on the first win only; gate open in the
      same transaction; gate endpoint unlocks, refuses closed/unknown/missing-target;
      same fight id replays without double damage; upload guard; locked-region 400; debug
      endpoints 404 in prod config. `tools/run-server-tests.sh` passes.

## Context
- Memory: memory/systems.md (Server move; Combat; Health, loss and regen)
- May read: `Server/`, `Assets/Scripts/CombatCore/`, `Assets/Scripts/Progression/SaveData.cs`
  (field names), `Assets/Scripts/Network/IServerClient.cs`
- May write: `Server/src/`, `Server/tests/`, `Server/docker-compose.yml` (dev flag only)

## Out of scope
- Client flow (060), Ambush on the server, Ambush grace guard (072), world/raid bosses,
  boss leaderboards, deploy.

## Notes
- Parallel: no Unity; runs alongside 058, 060 prep or any Unity agent.
- Rewards (gold, XP, loot, the key item) roll on the client (current authority split);
  boss HP, gate opening and region unlocks are server-owned.
- Question for Miles: after a boss is beaten, should it respawn at full HP and be re-fightable for its normal loot (proposed), with the key item granted only once? (resolved: Region Gate design; the boss respawns and stays fightable so its key item can be farmed as a chance drop)
  - Answered (Miles, 2026-12-10): I want to rework the idea of how to get to the next region. It should be an encounter called a region gate and the region gate to the next area only gets added into the feed when the boss of the region is defeated. The boss can drop a bunch of loot, but the bosses key item should have a chance to drop. the bosses key item will be a strong crafting component
- Question for Miles: boss HP regen is 10% of max per hour in the draft data. Keep as placeholder for 066 to tune, or do you have a target (e.g. "a boss left at 30% is back to full in a day")? (resolved: placeholder data)
  - Answered (Miles, 2026-12-10): no hard numbers for now we can rebalance later
- Question for Miles: region Ambushes (more of them now, via swipe pressure) still resolve on the device. Spec server-side Ambush resolution as part of this feature set, or keep it for later? (resolved: server-side resolution stays out; grace periods in 071/072)
  - Answered (Miles, 2026-12-10): we need to tone ambushes way down. A new player should not experience an ambush within the first 30(up to change) encounters. there needs to be a grace period for new accounts to get used to the game. there should also be a grace period for the first 10 encounters when first opening up the game and this can reset every hour to avoid people opening and closing the app to avoid immediate ambushes.
- Approved for merge (Miles, 2026-12-11).
