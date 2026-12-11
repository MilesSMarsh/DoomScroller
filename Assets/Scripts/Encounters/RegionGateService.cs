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

    // Entering a Region Gate card (060). Online, the server validates the gate and answers with
    // the unlocked list; only that answer unlocks and teleports. The offline build applies the
    // same rule locally. A gate whose target has no region asset is closed: no action.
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

        public async Task<GateEntryResult> EnterAsync(EncounterData gate)
        {
            if (IsClosed(gate, _regions.Catalog))
            {
                return new GateEntryResult(GateEntryStatus.Closed, "Not open yet.");
            }

            if (!_bosses.IsGateOpen(gate.Id))
            {
                return new GateEntryResult(GateEntryStatus.NotOpen, "Defeat the boss to open this gate.");
            }

            if (_client.IsOffline)
            {
                var unlocked = _regions.Unlocked.ToList();
                unlocked.Add(gate.targetRegionId);
                _regions.ApplyServerRegions(gate.targetRegionId, unlocked);
                return new GateEntryResult(GateEntryStatus.Entered);
            }

            GateResponse response;
            try
            {
                response = await _client.EnterGateAsync(gate.Id);
            }
            catch (Exception e)
            {
                return new GateEntryResult(GateEntryStatus.Error, "Could not reach the server: " + e.Message);
            }

            if (!response.Ok)
            {
                var message = !string.IsNullOrEmpty(response.Error) ? response.Error
                    : response.Status == 0 ? "Could not reach the server." : "The gate would not open.";
                return new GateEntryResult(GateEntryStatus.Error, message);
            }

            _takeRevision?.Invoke(response.Revision);
            _regions.ApplyServerRegions(response.CurrentRegionId, response.UnlockedRegionIds);
            return new GateEntryResult(GateEntryStatus.Entered);
        }
    }
}
