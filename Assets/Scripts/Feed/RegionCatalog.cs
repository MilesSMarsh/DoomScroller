using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DoomScroller.Feed
{
    // The loaded set of regions, ordered by `order`. Plain C# so tests build one from
    // in-memory definitions. Empty when no region asset exists (the feed then falls back
    // to every non-Landing card).
    public class RegionCatalog
    {
        private readonly List<RegionDefinition> _regions;

        public RegionCatalog(IEnumerable<RegionDefinition> regions)
        {
            _regions = new List<RegionDefinition>();
            var seen = new HashSet<string>();
            foreach (var region in (regions ?? Enumerable.Empty<RegionDefinition>())
                         .Where(r => r != null && !string.IsNullOrEmpty(r.regionId))
                         .OrderBy(r => r.order).ThenBy(r => r.regionId, System.StringComparer.Ordinal))
            {
                if (seen.Add(region.regionId))
                {
                    _regions.Add(region);
                }
                else
                {
                    Debug.LogWarning($"RegionCatalog: duplicate regionId '{region.regionId}' ignored.");
                }
            }
        }

        public static RegionCatalog LoadFromResources() =>
            new(Resources.LoadAll<RegionDefinition>(RegionDefinition.ResourcesPath));

        public IReadOnlyList<RegionDefinition> Regions => _regions;
        public bool IsEmpty => _regions.Count == 0;

        // The order-1 (lowest order) region, or null when there are none.
        public RegionDefinition First => _regions.Count > 0 ? _regions[0] : null;

        public RegionDefinition Find(string id) =>
            string.IsNullOrEmpty(id) ? null : _regions.Find(r => r.regionId == id);

        public RegionDefinition FindByBoss(string bossId) =>
            string.IsNullOrEmpty(bossId) ? null : _regions.Find(r => r.boss != null && r.boss.Id == bossId);

        public RegionDefinition FindByGate(string gateId) =>
            string.IsNullOrEmpty(gateId) ? null : _regions.Find(r => r.gate != null && r.gate.Id == gateId);

        public bool Contains(string id) => Find(id) != null;

        // Feed-eligible encounters (from `all`) that no region lists.
        public List<EncounterData> Unassigned(IEnumerable<EncounterData> all)
        {
            var assigned = new HashSet<EncounterData>();
            foreach (var region in _regions)
            {
                if (region.cards != null)
                {
                    assigned.UnionWith(region.cards.Where(c => c != null));
                }
            }

            return all.Where(e => e != null && RegionFeedDrawer.IsFeedEligible(e) && !assigned.Contains(e)).ToList();
        }
    }
}
