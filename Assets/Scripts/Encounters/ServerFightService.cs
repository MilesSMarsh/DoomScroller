using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoomScroller.Feed;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.Progression;
using UnityEngine;

namespace DoomScroller.Encounters
{
    // One tap-in on a fight card. The id is generated once and reused by every retry, so the
    // server returns the stored fight instead of rolling a second one. The replay numbers
    // are captured before the commit, because the commit changes the profile they come from.
    public sealed class ServerFightAttempt
    {
        public string FightId;
        public string EncounterId;
        public int StartHp;
        public int EnemyMaxHp;
        // A boss starts at its remaining HP; 0 = full (every other fight).
        public int EnemyStartHp;
        public int ReviveHp;
        public int ReviveCountBefore;
    }

    // Plain-C# side of "feed fights commit through the server" (task 017): commit with a
    // stable id, apply the server's profile changes to the local profile exactly once, and
    // pending-fight recovery. No UnityEngine objects other than PlayerHealth/PlayerLoadout.
    public sealed class ServerFightService
    {
        public const int MaxConflictRetries = 2;
        // Used only to draw a recovered (pending) fight's Revive HP bar; the potion that
        // fired is already gone from the loaded profile, so its percent is unknown.
        public const int AssumedRevivePercent = 50;

        private readonly IServerClient _client;
        private readonly Func<bool> _reviveArmed;
        private readonly Action<int> _takeRevision;
        private readonly Func<string> _newId;
        private readonly HashSet<string> _applied = new HashSet<string>();

        public ServerFightService(IServerClient client, Func<bool> reviveArmed, Action<int> takeRevision, Func<string> newId = null)
        {
            _client = client;
            _reviveArmed = reviveArmed;
            _takeRevision = takeRevision;
            _newId = newId ?? (() => Guid.NewGuid().ToString("N"));
        }

        public ServerFightAttempt Begin(string encounterId, int startHp, int enemyMaxHp, int reviveHp, int reviveCountBefore)
        {
            return new ServerFightAttempt
            {
                FightId = _newId(), EncounterId = encounterId, StartHp = startHp, EnemyMaxHp = enemyMaxHp,
                ReviveHp = reviveHp, ReviveCountBefore = reviveCountBefore
            };
        }

        // One logical commit: a 409 (profile changed mid-fight) is resent with the same id a
        // couple of times. Any other failure is returned for the caller to retry later.
        public async Task<FightResponse> CommitAsync(ServerFightAttempt attempt)
        {
            FightResponse response = default;
            for (var i = 0; i <= MaxConflictRetries; i++)
            {
                try
                {
                    response = await _client.CommitFightAsync(attempt.FightId, attempt.EncounterId, _reviveArmed());
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[ServerFight] Commit failed: " + e.Message);
                    return new FightResponse(0, false, null, null, 0, false, 0, null, null);
                }

                if (response.Status != 409)
                {
                    break;
                }
            }

            return response;
        }

        public async Task<FightResponse> GetPendingAsync()
        {
            try
            {
                return await _client.GetPendingFightAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ServerFight] Pending check failed: " + e.Message);
                return new FightResponse(0, false, null, null, 0, false, 0, null, null);
            }
        }

        public async Task<bool> AcknowledgeAsync(string fightId)
        {
            try
            {
                return await _client.AcknowledgeFightAsync(fightId);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ServerFight] Ack failed: " + e.Message);
                return false;
            }
        }

        // The server already changed its copy of the profile (HP loss on a defeat, a spent
        // Revive). Take its revision and make the local copy match, once per fight id. The
        // "already lower / already spent" checks keep this safe if a reload of the server
        // profile (409, retry after reconnect) got there first. True when anything was applied.
        public bool ApplyCommitted(ServerFightAttempt attempt, FightResponse response, PlayerHealth health, PlayerLoadout loadout,
            BossProgress bosses = null, RegionProgress regions = null)
        {
            if (!_applied.Add(attempt.FightId))
            {
                return false;
            }

            _takeRevision?.Invoke(response.Revision);
            var changed = false;

            if (response.Result != null && response.Result.outcome == CombatCore.FightOutcome.Loss &&
                health.CurrentMaxHealth >= attempt.StartHp)
            {
                health.ApplyDefeatPenalty();
                changed = true;
            }

            if (bosses != null && response.HasBoss)
            {
                ApplyBoss(attempt.EncounterId, response, bosses, regions);
                changed = true;
            }

            if (response.ReviveFired && loadout != null && CountRevivePotions(loadout) >= attempt.ReviveCountBefore)
            {
                loadout.ConsumeRevivePotion(loadout.GetBestRevivePotion());
                changed = true;
            }

            return changed;
        }

        // The boss fields of a response go to the local boss state (the server's numbers
        // overwrite any local estimate).
        public static void ApplyBoss(string bossId, FightResponse response, BossProgress bosses, RegionProgress regions)
        {
            var gateId = regions?.Catalog.FindByBoss(bossId)?.gate?.Id;
            // Unlock first so the gate card (queued by GateOpened) already finds its target open.
            ApplyUnlockedRegions(response, regions);
            bosses.ApplyFightResponse(bossId, response.BossHpAfter, response.TimesDefeated, response.GateOpened, gateId);
        }

        // A boss win's unlocked list (073): the player stays in the current region.
        public static void ApplyUnlockedRegions(FightResponse response, RegionProgress regions)
        {
            if (regions != null && response.UnlockedRegionIds != null && response.UnlockedRegionIds.Length > 0)
            {
                regions.ApplyServerRegions(regions.Current, response.UnlockedRegionIds);
            }
        }

        // A pending fight was already applied to the profile that just loaded; only the
        // bookkeeping is needed so it is never applied again.
        public void MarkAlreadyApplied(string fightId)
        {
            _applied.Add(fightId);
        }

        public static int CountRevivePotions(PlayerLoadout loadout)
        {
            return loadout.GetAllInventory().Count(i => i.potionEffect == PotionEffect.Revive);
        }

        // Start HP for replaying a recovered fight: a win left HP alone; a loss already
        // lowered it, so add the penalty back.
        public static int RecoveredStartHp(PlayerHealth health, CombatCore.FightResult result)
        {
            if (result == null || result.outcome != CombatCore.FightOutcome.Loss)
            {
                return health.CurrentMaxHealth;
            }

            var penalty = PlayerHealth.DefeatPenaltyFor(health.TrueMaxHealth);
            return Mathf.Min(health.TrueMaxHealth, health.CurrentMaxHealth + penalty);
        }
    }
}
