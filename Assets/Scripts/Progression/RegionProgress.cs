using System;
using System.Collections.Generic;
using System.Linq;
using DoomScroller.Feed;

namespace DoomScroller.Progression
{
    // Which region the player is in and which are unlocked. Plain C#, owned by
    // ProfileController. With no region assets the ids stay empty. The order-1 region is
    // always unlocked; a region opens only via Unlock (Region Gate, 057/059/060).
    public class RegionProgress
    {
        private readonly RegionCatalog _catalog;
        private readonly List<string> _unlocked = new();

        public RegionCatalog Catalog => _catalog;
        public string Current { get; private set; }
        public IReadOnlyList<string> Unlocked => _unlocked;

        // Fires on any change (travel, unlock) and after a server load (NotifyLoaded).
        public event Action Changed;

        public RegionProgress(RegionCatalog catalog)
        {
            _catalog = catalog;
            LoadState(null, null);
        }

        public bool IsUnlocked(string id) => !string.IsNullOrEmpty(id) && _unlocked.Contains(id);

        // False (no change) for a locked or unknown id. Travelling to the current region
        // is a no-op that returns true.
        public bool TravelTo(string id)
        {
            if (!IsUnlocked(id))
            {
                return false;
            }

            if (id != Current)
            {
                Current = id;
                Changed?.Invoke();
            }

            return true;
        }

        // False when the id is unknown or already unlocked.
        public bool Unlock(string id)
        {
            if (!_catalog.Contains(id) || IsUnlocked(id))
            {
                return false;
            }

            _unlocked.Add(id);
            Changed?.Invoke();
            return true;
        }

        // The server's answer to a Region Gate entry: its unlocked list and the region to
        // travel to. Fires Changed once (the feed then teleports and redraws).
        public void ApplyServerRegions(string currentId, IEnumerable<string> unlockedIds)
        {
            LoadState(currentId, unlockedIds);
            Changed?.Invoke();
        }

        public void UnlockAll()
        {
            var changed = false;
            foreach (var region in _catalog.Regions)
            {
                if (!_unlocked.Contains(region.regionId))
                {
                    _unlocked.Add(region.regionId);
                    changed = true;
                }
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        // Debug: the next unlocked region after Current by order, wrapping. False if none other.
        public bool TravelToNext()
        {
            var ids = _catalog.Regions.Select(r => r.regionId).Where(IsUnlocked).ToList();
            if (ids.Count < 2)
            {
                return false;
            }

            var next = ids[(ids.IndexOf(Current) + 1) % ids.Count];
            return TravelTo(next);
        }

        // Missing fields (old save) or stale ids fall back to the order-1 region. Silent,
        // like the other LoadState methods; call NotifyLoaded afterwards.
        public void LoadState(string currentId, IEnumerable<string> unlockedIds)
        {
            _unlocked.Clear();
            var first = _catalog.First?.regionId;
            if (first != null)
            {
                _unlocked.Add(first);
            }

            if (unlockedIds != null)
            {
                foreach (var id in unlockedIds)
                {
                    if (_catalog.Contains(id) && !_unlocked.Contains(id))
                    {
                        _unlocked.Add(id);
                    }
                }
            }

            Current = IsUnlocked(currentId) ? currentId : first;
        }

        public void NotifyLoaded() => Changed?.Invoke();

        public void CaptureInto(SaveData data)
        {
            data.currentRegionId = Current;
            data.unlockedRegionIds = new List<string>(_unlocked);
        }
    }
}
