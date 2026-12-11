using System;
using System.Collections.Generic;
using DoomScroller.Progression;

namespace DoomScroller.Feed
{
    // Decides when a region's boss and Region Gate cards take the place of a normal draw (060).
    // Each region counts the cards drawn since its boss / gate last appeared; every card has
    // bossChancePerCard of being the boss, and the boss is guaranteed once the count reaches
    // bossGuaranteeAfterCards. The gate follows the same rule once opened (its own counter),
    // and is also queued straight in after a boss win. Plain C#, injected Random.
    public class BossGatePlacer
    {
        // The boss is never offered within this many cards of a new game.
        public const int FirstCardsWithoutBoss = 10;

        private readonly Random _rng;
        private readonly RegionCatalog _catalog;
        private readonly Func<string, bool> _isGateOpen;
        private readonly Func<string, bool> _isRegionUnlocked;
        private readonly Dictionary<string, int> _bossCards = new();
        private readonly Dictionary<string, int> _gateCards = new();
        private readonly HashSet<string> _pendingGate = new();

        public int CardsDrawn { get; private set; }

        public BossGatePlacer(Random rng, RegionCatalog catalog, Func<string, bool> isGateOpen,
            Func<string, bool> isRegionUnlocked)
        {
            _rng = rng ?? new Random();
            _catalog = catalog;
            _isGateOpen = isGateOpen;
            _isRegionUnlocked = isRegionUnlocked;
        }

        public int BossCardCount(string regionId) => _bossCards.TryGetValue(regionId ?? "", out var n) ? n : 0;
        public int GateCardCount(string regionId) => _gateCards.TryGetValue(regionId ?? "", out var n) ? n : 0;
        public bool HasPendingGate(string regionId) => regionId != null && _pendingGate.Contains(regionId);

        // The region's gate is to be the next card drawn (its boss was just beaten).
        public void QueueGate(string regionId)
        {
            if (!string.IsNullOrEmpty(regionId))
            {
                _pendingGate.Add(regionId);
            }
        }

        // Next card for the region: its gate or boss when due, otherwise drawNormal().
        // isLive reports whether a card is already in the live window (never twice).
        public EncounterData Next(RegionDefinition region, Func<EncounterData, bool> isLive, Func<EncounterData> drawNormal)
        {
            if (region == null)
            {
                CardsDrawn++;
                return drawNormal();
            }

            var id = region.regionId;
            var special = TryGate(region, isLive) ?? TryBoss(region, isLive);
            CardsDrawn++;
            if (special != null)
            {
                if (special == region.gate)
                {
                    _gateCards[id] = 0;
                    _bossCards[id] = BossCardCount(id) + 1;
                }
                else
                {
                    _bossCards[id] = 0;
                    _gateCards[id] = GateCardCount(id) + 1;
                }

                return special;
            }

            _bossCards[id] = BossCardCount(id) + 1;
            _gateCards[id] = GateCardCount(id) + 1;
            return drawNormal();
        }

        private EncounterData TryGate(RegionDefinition region, Func<EncounterData, bool> isLive)
        {
            var gate = region.gate;
            if (gate == null || !_isGateOpen(gate.Id))
            {
                return null;
            }

            var target = gate.targetRegionId;
            if (_isRegionUnlocked(target))
            {
                _pendingGate.Remove(region.regionId);
                return null;
            }

            if (_pendingGate.Remove(region.regionId))
            {
                return gate;
            }

            // A gate whose target has no region asset is closed: shown once on opening only.
            if (!_catalog.Contains(target) || isLive(gate))
            {
                return null;
            }

            return Due(GateCardCount(region.regionId), region.gateGuaranteeAfterCards, region.bossChancePerCard) ? gate : null;
        }

        private EncounterData TryBoss(RegionDefinition region, Func<EncounterData, bool> isLive)
        {
            var boss = region.boss;
            if (boss == null || CardsDrawn < FirstCardsWithoutBoss || isLive(boss))
            {
                return null;
            }

            return Due(BossCardCount(region.regionId), region.bossGuaranteeAfterCards, region.bossChancePerCard) ? boss : null;
        }

        private bool Due(int cardsSince, int guaranteeAfter, float chance)
        {
            if (guaranteeAfter > 0 && cardsSince >= guaranteeAfter)
            {
                return true;
            }

            return _rng.NextDouble() < chance;
        }

        public void CaptureInto(SaveData data)
        {
            data.feedCardsDrawn = CardsDrawn;
            data.regionCardCounters = new List<RegionCardCounter>();
            var ids = new HashSet<string>(_bossCards.Keys);
            ids.UnionWith(_gateCards.Keys);
            foreach (var id in ids)
            {
                data.regionCardCounters.Add(new RegionCardCounter
                {
                    regionId = id, bossCards = BossCardCount(id), gateCards = GateCardCount(id)
                });
            }
        }

        public void LoadState(SaveData data)
        {
            _bossCards.Clear();
            _gateCards.Clear();
            _pendingGate.Clear();
            CardsDrawn = Math.Max(0, data?.feedCardsDrawn ?? 0);
            if (data?.regionCardCounters == null)
            {
                return;
            }

            foreach (var c in data.regionCardCounters)
            {
                if (!string.IsNullOrEmpty(c.regionId))
                {
                    _bossCards[c.regionId] = Math.Max(0, c.bossCards);
                    _gateCards[c.regionId] = Math.Max(0, c.gateCards);
                }
            }
        }
    }
}
