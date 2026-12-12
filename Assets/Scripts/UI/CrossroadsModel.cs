using System;
using System.Collections.Generic;
using DoomScroller.Feed;
using DoomScroller.Progression;

namespace DoomScroller.UI
{
    public enum RegionRowState { Current, Unlocked, Locked }

    public readonly struct RegionRow
    {
        public readonly string Id;
        public readonly string Name;
        public readonly RegionRowState State;
        // Locked rows: the gate hint. Others: empty.
        public readonly string Label;
        // Extra per-region line from CrossroadsModel.ExtraText (061: boss/gate status). Empty by default.
        public readonly string Extra;

        public bool CanTravel => State == RegionRowState.Unlocked;

        public RegionRow(string id, string name, RegionRowState state, string label, string extra)
        {
            Id = id;
            Name = name;
            State = state;
            Label = label;
            Extra = extra;
        }
    }

    // Presentation logic for the Village Crossroads. Plain C#; the view only renders Rows
    // and calls Travel.
    public class CrossroadsModel
    {
        public const string LockedLabel = "Beat the previous region's boss to unlock";

        private readonly RegionProgress _progress;
        private readonly BossProgress _bosses;

        // Hook for 061: per-region boss/gate status text shown under the row. Null = none.
        public Func<RegionDefinition, string> ExtraText { get; set; }

        public CrossroadsModel(RegionProgress progress, BossProgress bosses)
        {
            _progress = progress;
            _bosses = bosses;
            ExtraText = region => _progress.IsUnlocked(region.regionId) ? BossText.CrossroadsStatus(region, _bosses) : "";
        }

        // The Crossroads exists once the order-1 region's boss has been beaten at least once.
        public bool IsAvailable
        {
            get
            {
                var first = _progress.Catalog.First;
                return first != null && first.boss != null && _bosses.TimesDefeated(first.boss.Id) >= 1;
            }
        }

        // Region assets in `order` (the catalog's order); regions with no asset never appear.
        public List<RegionRow> Rows()
        {
            var rows = new List<RegionRow>();
            RegionDefinition previous = null;
            foreach (var region in _progress.Catalog.Regions)
            {
                var state = region.regionId == _progress.Current ? RegionRowState.Current
                    : _progress.IsUnlocked(region.regionId) ? RegionRowState.Unlocked
                    : RegionRowState.Locked;
                var name = string.IsNullOrEmpty(region.displayName) ? region.regionId : region.displayName;
                var locked = state == RegionRowState.Locked;
                rows.Add(new RegionRow(region.regionId, name, state,
                    locked ? BossText.CrossroadsLockedLabel(previous?.boss) : "",
                    ExtraText?.Invoke(region) ?? ""));
                previous = region;
            }

            return rows;
        }

        // True when the feed should now show the new region (or already did).
        public bool Travel(string id) => _progress.TravelTo(id);
    }
}
