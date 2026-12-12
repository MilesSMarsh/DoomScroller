using System;
using System.Collections.Generic;

namespace DoomScroller.Feed
{
    // Draws feed cards for one region: picks an EncounterType by the region's weights, then
    // a card of that type from a per-type shuffle bag (each card once per pass). Types with
    // no drawable card are skipped; FeedDrawRules still applies. Plain C#, injected Random.
    public class RegionFeedDrawer
    {
        private readonly Random _rng;
        private readonly Dictionary<EncounterType, List<EncounterData>> _cards = new();
        private readonly Dictionary<EncounterType, List<int>> _bags = new();
        private readonly Dictionary<EncounterType, float> _weights = new();
        private readonly List<EncounterType> _types = new();

        // `weights` null = weight 1 per card of the type (uniform over cards).
        public RegionFeedDrawer(Random rng, IEnumerable<EncounterData> cards,
            IEnumerable<RegionTypeWeight> weights = null)
        {
            _rng = rng;
            foreach (var card in cards)
            {
                if (!IsFeedEligible(card))
                {
                    continue;
                }

                if (!_cards.TryGetValue(card.type, out var list))
                {
                    list = new List<EncounterData>();
                    _cards[card.type] = list;
                    _bags[card.type] = new List<int>();
                    _types.Add(card.type);
                }

                if (!list.Contains(card))
                {
                    list.Add(card);
                }
            }

            _types.Sort();
            foreach (var type in _types)
            {
                _weights[type] = weights == null ? _cards[type].Count : 0f;
            }

            if (weights != null)
            {
                foreach (var w in weights)
                {
                    if (_weights.ContainsKey(w.type) && w.weight > 0f)
                    {
                        _weights[w.type] += w.weight;
                    }
                }
            }
        }

        // Landing, Boss and RegionGate are never drawn by the shuffle (060 places the boss
        // and gate); a Resource card with no thresholds can't pay out.
        public static bool IsFeedEligible(EncounterData e) =>
            e != null && e.type != EncounterType.Landing && e.type != EncounterType.Boss
            && e.type != EncounterType.RegionGate
            && (e.type != EncounterType.Resource || (e.resourceThresholds != null && e.resourceThresholds.Length > 0));

        public bool HasCards => _types.Count > 0;

        // Weighted type draw among types that have cards, weight > 0 and are drawable.
        // False when nothing qualifies (caller may DrawAny).
        public bool TryDraw(bool playerAtFloor, out EncounterData card, SwipePressure pressure = null, bool ambushGraceActive = false)
        {
            var total = 0f;
            foreach (var type in _types)
            {
                if (FeedDrawRules.IsDrawable(type, playerAtFloor, ambushGraceActive))
                {
                    total += WeightOf(type, pressure);
                }
            }

            if (total <= 0f)
            {
                card = null;
                return false;
            }

            var roll = (float)(_rng.NextDouble() * total);
            EncounterType? last = null;
            foreach (var type in _types)
            {
                var weight = WeightOf(type, pressure);
                if (!FeedDrawRules.IsDrawable(type, playerAtFloor, ambushGraceActive) || weight <= 0f)
                {
                    continue;
                }

                last = type;
                roll -= weight;
                if (roll < 0f)
                {
                    break;
                }
            }

            card = DrawOfType(last.Value);
            return true;
        }

        private float WeightOf(EncounterType type, SwipePressure pressure) =>
            pressure == null ? _weights[type] : _weights[type] * pressure.WeightMultiplier(type);

        // Fallback ignoring weights and floor rules: any card, or null if there are none.
        public EncounterData DrawAny()
        {
            if (_types.Count == 0)
            {
                return null;
            }

            return DrawOfType(_types[_rng.Next(_types.Count)]);
        }

        private EncounterData DrawOfType(EncounterType type)
        {
            var list = _cards[type];
            var bag = _bags[type];
            if (bag.Count == 0)
            {
                for (var i = 0; i < list.Count; i++)
                {
                    bag.Add(i);
                }

                for (var i = bag.Count - 1; i > 0; i--)
                {
                    var j = _rng.Next(i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }
            }

            var index = bag[bag.Count - 1];
            bag.RemoveAt(bag.Count - 1);
            return list[index];
        }
    }
}
