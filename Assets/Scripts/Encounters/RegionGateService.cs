using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoomScroller.Feed;
using DoomScroller.Network;
using DoomScroller.Progression;

namespace DoomScroller.Encounters
{
    public enum GateEntryStatus { Entered, Closed, NotOpen, Error }

    public readonly struct GateEntryResult
    {
        public readonly GateEntryStatus Status;
        public readonly string Message;
        public GateEntryResult(GateEntryStatus status, string message = null) { Status = status; Message = message; }
    }

    // Entering a Region Gate card (060, 074). A boss win unlocks the target, so Enter just
    // travels (no server call); a locked target is NotOpen. A gate whose target has no region asset is closed: no action.
    public sealed class RegionGateService
    {
        private readonly IServerClient _client;
        private readonly RegionProgress _regions;
        private readonly BossProgress _bosses;
        private readonly Action<int> _takeRevision;

        public RegionGateService(IServerClient client, RegionProgress regions, BossProgress bosses, Action<int> takeRevision = null)
        {
            _client = client;
            _regions = regions;
            _bosses = bosses;
            _takeRevision = takeRevision;
        }

        public static bool IsClosed(EncounterData gate, RegionCatalog catalog) =>
            gate == null || !catalog.Contains(gate.targetRegionId);

        public Task<GateEntryResult> EnterAsync(EncounterData gate)
        {
            if (IsClosed(gate, _regions.Catalog))
            {
                return Task.FromResult(new GateEntryResult(GateEntryStatus.Closed, "Not open yet."));
            }

            if (!_bosses.IsGateOpen(gate.Id))
            {
                return Task.FromResult(new GateEntryResult(GateEntryStatus.NotOpen, "Defeat the boss to open this gate."));
            }

            // The boss win already unlocked the target (074): travelling needs no server call.
            if (_regions.TravelTo(gate.targetRegionId))
            {
                return Task.FromResult(new GateEntryResult(GateEntryStatus.Entered));
            }

            return Task.FromResult(new GateEntryResult(GateEntryStatus.NotOpen, "Defeat the boss to open this gate."));
        }
    }
}
