using System;
using System.Collections.Generic;
using DoomScroller.Feed;

namespace DoomScroller.Progression
{
    // Client copy of the player's boss state: remaining HP per boss, times defeated and which
    // Region Gates are open. The server owns it (profile "bossState", overwritten by every fight
    // response); between loads regen is estimated locally with the server's rule. The offline
    // build keeps it in SaveData.bossProgress / openGateIds instead. Plain C#.
    public class BossProgress
    {
        private sealed class State
        {
            public int Hp;
            public long LastUtcTicks;
            public int Defeated;
        }

        private readonly Dictionary<string, State> _bosses = new();
        private readonly HashSet<string> _openGates = new();
        private readonly Func<DateTime> _utcNow;

        public BossProgress(Func<DateTime> utcNow = null)
        {
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        // Any change to HP, defeats or gates (fight response, load, debug).
        public event Action Changed;

        // A gate was newly opened (or its opening was replayed from a pending fight).
        public event Action<string> GateOpened;

        public bool IsGateOpen(string gateId) => !string.IsNullOrEmpty(gateId) && _openGates.Contains(gateId);

        public int TimesDefeated(string bossId) =>
            bossId != null && _bosses.TryGetValue(bossId, out var s) ? s.Defeated : 0;

        // Remaining HP now: stored HP plus regen since the stored clock, capped at max. Full
        // for a boss never fought. Same rule as the server (RegionState.ApplyRegen).
        public int CurrentHp(EncounterData boss)
        {
            var max = boss.enemyHealth;
            if (!_bosses.TryGetValue(boss.Id, out var st))
            {
                return max;
            }

            var hp = Math.Max(1, Math.Min(st.Hp, max));
            if (hp >= max)
            {
                return max;
            }

            var now = _utcNow();
            var last = new DateTime(Math.Max(0, Math.Min(st.LastUtcTicks, now.Ticks)), DateTimeKind.Utc);
            var perHour = max * (double)boss.bossHpRegenPercentPerHour / 100.0;
            if (perHour <= 0)
            {
                return hp;
            }

            var gain = (long)Math.Floor((now - last).TotalHours * perHour + 1e-9);
            return gain > 0 ? (int)Math.Min(max, hp + gain) : hp;
        }

        // Applies a server fight response's boss fields. gateId is the boss region's gate
        // card id (null if none); it is opened when the response says gateOpened.
        public void ApplyFightResponse(string bossId, int hpAfter, int timesDefeated, bool gateOpened, string gateId)
        {
            _bosses[bossId] = new State { Hp = hpAfter, LastUtcTicks = _utcNow().Ticks, Defeated = timesDefeated };
            var opened = gateOpened && !string.IsNullOrEmpty(gateId) && _openGates.Add(gateId);
            Changed?.Invoke();
            if (opened)
            {
                GateOpened?.Invoke(gateId);
            }
        }

        // Re-announces an opened gate (a recovered pending fight that opened it).
        public void NotifyGateOpened(string gateId)
        {
            if (IsGateOpen(gateId))
            {
                GateOpened?.Invoke(gateId);
            }
        }

        // Offline rules, mirroring the server: a win respawns the boss at full HP, +1 defeated
        // and opens the gate; a loss keeps the damage dealt (at least 1 HP left).
        public void RecordLocal(EncounterData boss, string gateId, bool won, int finalEnemyHp)
        {
            var defeated = TimesDefeated(boss.Id);
            var hp = boss.enemyHealth;
            if (won)
            {
                defeated++;
            }
            else
            {
                hp = Math.Max(1, Math.Min(finalEnemyHp, boss.enemyHealth));
            }

            ApplyFightResponse(boss.Id, hp, defeated, won, gateId);
        }

        // Debug: remaining HP as a fraction of max, regen clock restarted.
        public void DebugSetHp(EncounterData boss, int hp)
        {
            ApplyFightResponse(boss.Id, Math.Max(1, Math.Min(hp, boss.enemyHealth)), TimesDefeated(boss.Id), false, null);
        }

        // Server profile: "bossState" is authoritative when present. Otherwise the offline lists
        // in the save are used. A save with neither (older save) leaves everything empty.
        public void LoadFrom(string profileJson, SaveData save)
        {
            _bosses.Clear();
            _openGates.Clear();

            var parsed = ParseServerState(profileJson);
            if (!parsed && save != null)
            {
                foreach (var e in save.bossProgress)
                {
                    _bosses[e.bossId] = new State { Hp = e.hp, LastUtcTicks = e.lastUtcTicks, Defeated = e.defeated };
                }

                foreach (var g in save.openGateIds)
                {
                    _openGates.Add(g);
                }
            }
        }

        public void NotifyLoaded() => Changed?.Invoke();

        public void CaptureInto(SaveData data)
        {
            data.bossProgress = new List<BossStateEntry>();
            foreach (var kv in _bosses)
            {
                data.bossProgress.Add(new BossStateEntry
                {
                    bossId = kv.Key, hp = kv.Value.Hp, lastUtcTicks = kv.Value.LastUtcTicks, defeated = kv.Value.Defeated
                });
            }

            data.openGateIds = new List<string>(_openGates);
        }

        private bool ParseServerState(string json)
        {
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"bossState\"", StringComparison.Ordinal) < 0)
            {
                return false;
            }

            if (MiniJson.Parse(json) is not Dictionary<string, object> root ||
                !root.TryGetValue("bossState", out var raw) || raw is not Dictionary<string, object> state)
            {
                return false;
            }

            if (state.TryGetValue("bosses", out var b) && b is Dictionary<string, object> bosses)
            {
                foreach (var kv in bosses)
                {
                    if (kv.Value is Dictionary<string, object> d)
                    {
                        _bosses[kv.Key] = new State
                        {
                            Hp = d.TryGetValue("hp", out var hp) ? MiniJson.AsInt(hp) : int.MaxValue,
                            LastUtcTicks = d.TryGetValue("lastUtcTicks", out var t) ? MiniJson.AsLong(t) : 0,
                            Defeated = d.TryGetValue("defeated", out var df) ? MiniJson.AsInt(df) : 0
                        };
                    }
                }
            }

            if (state.TryGetValue("gatesOpen", out var g) && g is List<object> gates)
            {
                foreach (var o in gates)
                {
                    if (o is string s)
                    {
                        _openGates.Add(s);
                    }
                }
            }

            return true;
        }
    }
}
