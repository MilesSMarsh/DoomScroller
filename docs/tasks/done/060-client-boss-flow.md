# 060 — Client: boss and Region Gate placement, server boss fights, boss loot, gate travel

**Owner:** gameplay-engineer
**Size:** L
**Status:** done
**GDD:** docs/gdd/GDD.md#boss-types (Solo boss), #feed-generation (Regions), #encounter-types (Boss)
**Depends on:** 057, 058, 059

## Goal
Each region's boss shows up as a rare card that is guaranteed after enough cards, fights
resolve on the server against its remaining HP, a win drops a big loot package with a
chance at the key item, and beating it puts the Region Gate in the feed; entering the
gate unlocks the next region and teleports the player there.

## Acceptance criteria
- [x] Boss placement: each drawn card has `RegionDefinition.bossChancePerCard` chance to be
      the current region's boss; if it hasn't appeared in `bossGuaranteeAfterCards` (20)
      cards drawn in that region, the next card is the boss. Counter per region in
      `SaveData` (additive), reset when the boss card is drawn. Never within the first 10
      cards of a new game, never twice in the live window; Ambush/pressure/grace rules
      don't apply to it. A beaten boss keeps appearing (respawned at full HP).
- [x] Gate placement: when a fight response reports `gateOpened`, the region's gate card
      is inserted as the next card. Until its target region is unlocked it keeps
      appearing by the same rare-plus-guaranteed rule (`gateGuaranteeAfterCards`, its own
      counter). A gate whose target has no region asset (Forest → Desert) is closed: it is
      inserted once on opening and not redrawn. A gate is never drawn once its target is
      unlocked or before its region's gate is open.
- [x] Gate commit: an open gate's Enter calls `IServerClient` `POST /regions/gate`; on
      success `RegionProgress` applies the unlock and travels (051 teleport). A closed
      gate has no action. An error shows a message and stays on the feed.
- [x] Client boss state (`Progression/BossProgress`, plain C#) read from the server
      profile: remaining HP, max, times defeated, gate open; regen estimated locally
      between loads with the same rule as the server, overwritten by every server
      response.
- [x] Commit goes through `ServerFightService` (`POST /fights`); the replay starts the
      boss at its remaining HP; the response's boss fields are applied to the local
      profile once per fight id (same pattern as `ApplyCommitted`). Pending-fight replay
      handles a boss fight. No device fallback for bosses: a 400 shows an error and
      returns to the feed.
- [x] Win odds for a boss card are estimated against its remaining HP.
- [x] A win rolls the boss's loot package on the client, plus the key item at
      `keyItemRarity` with probability `keyItemDropChance`, both through 056's max-HP
      scaling (injected `System.Random`). `RegionProgress` takes unlocks from the server
      profile.
- [x] `IServerClient`: boss fields on the fight response, the gate call, debug calls for
      059's dev endpoints. Debug panel: "Set boss HP 10%", "Defeat boss (open gate)"
      (server dev endpoints; hidden/disabled offline), replacing 051's local unlock button.
- [x] Offline build (`LocalServerClient`): boss fights, gate opening and gate entry
      resolve locally with the same rules (persisted boss HP in the local profile), so the
      itch.io demo can reach the Forest.
- [x] EditMode tests (fake transport): boss guaranteed by card 20 and chance rate over
      seeded draws; first-10 rule; gate inserted after `gateOpened`, redrawn until used,
      closed gate once only, never after unlock; apply-once; unlock applied from the
      server only; key-item drop rate within ±2% of chance × scaling over 10k seeded
      wins; remaining-HP odds; offline rules. Full `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/systems.md (Combat; Feed; Save and persistence; Debug tools)
- May read: `Assets/Scripts/Feed/`, `Assets/Scripts/Encounters/ServerFightService.cs`,
  `CombatResolutionView.cs`, `EncounterFlowController.cs`, `Assets/Scripts/Network/`,
  `Assets/Scripts/Progression/` (RegionProgress, SaveData, RewardGenerator, RewardScaling),
  `Assets/Scripts/Combat/`, `Assets/Scripts/UI/DebugPanelController.cs`, the 059 response
  shapes in `Server/src/DoomScroller.Server/`
- May write: `Assets/Scripts/Feed/`, `Assets/Scripts/Encounters/` (flow and service, not
  layout), `Assets/Scripts/Network/`, `Assets/Scripts/Progression/`,
  `DebugPanelController.cs`, `Assets/Tests/EditMode/`

## Out of scope
- Boss and gate card and result presentation (061), styling (062), tuning (066/067),
  recipes (063).

## Notes
- Parallel: pair with an analyst; not with 061 (both touch feed/encounter views).
- Size L: if it doesn't fit one session, split gate placement/commit into its own spec
  (next free number) rather than cutting tests.
- "Cards drawn in the region" counts cards drawn into that region's feed; travel doesn't
  reset another region's counter.
- Question for Miles: how should a region's boss appear? Proposed: a boss card every ~20 cards in its region (tunable), plus nothing else. Alternatives: always reachable from the travel sheet, or a rare random card. (resolved: rare card, guaranteed after 20)
  - Answered (Miles, 2026-12-10): it should be a rare card, but guaranteed after so many encounters lets start with 20
- Question for Miles: boss and gate presentation is a bare toast and the existing card fallbacks; 061 should style the card, result and error message. Boss/gate counters ride the next normal save (not saved per draw), and a closed gate (Forest to Desert) is shown once on opening and not after a reload. (answered below)
  - Answered (Miles, 2026-12-11): ok
- [x] (manual, Miles) Editor: Debug panel "Defeat boss (open gate)", then scroll: gate card is next; Enter teleports to Forest and clears the feed (online against docker-compose, and offline build).
- [x] (manual, Miles) Fight the boss after "Set boss HP 10%": HP bar starts low; a loss keeps the damage.
- Approved for merge (Miles, 2026-12-11).
