using System;
using System.Collections.Generic;
using DoomScroller.Combat;
using DoomScroller.Feed;
using DoomScroller.Progression;
using Random = System.Random;

namespace DoomScroller.Editor
{
    public enum SessionPolicy
    {
        // Commits to every Treasure/Resource and every fight the badge doesn't call a Long Shot.
        Engage,

        // Commits only to Treasure/Resource and Likely fights; swipes past the rest quickly.
        Skim
    }

    public class SessionSummary
    {
        public string Loadout, Region;
        public SessionPolicy Policy;
        public int Sessions, Cleared, ReachedHalf, ReachedFloor;
        public double MeanMinutes, MinutesToHalf, MinutesToFloor, ClearMinutes;
        public double LossesPerHour, AmbushesPerHour, XpPerMinute, GoldPerMinute;
    }

    // One simulated feed session: real RegionFeedDrawer, SwipePressure, NoRiskStreak,
    // AmbushGrace, BossGatePlacer and PlayerHealth on a simulated clock, with the player
    // following a skip policy. Ends at the win that opens the Region Gate (the boss win)
    // or after maxSessionMinutes.
    public static class BalanceSimSession
    {
        private sealed class Raw
        {
            public bool Cleared;
            public double Seconds, ClearSeconds = double.NaN, HalfSeconds = double.NaN, FloorSeconds = double.NaN;
            public int Losses, Ambushes;
            public double Xp, Gold;
        }

        public static SessionSummary Summarize(SimConfig config, SimPlayer player, RegionDefinition region, SessionPolicy policy, int sessions)
        {
            var s = new SessionSummary { Loadout = player.Name, Region = region.regionId, Policy = policy, Sessions = sessions };
            double seconds = 0, losses = 0, ambushes = 0, xp = 0, gold = 0, clear = 0, half = 0, floor = 0;
            for (var i = 0; i < sessions; i++)
            {
                var r = Run(config, player, region, policy, BalanceSim.Seed(config.seed, "session", player.Name, region.regionId, policy, i));
                seconds += r.Seconds;
                losses += r.Losses;
                ambushes += r.Ambushes;
                xp += r.Xp;
                gold += r.Gold;
                if (r.Cleared)
                {
                    s.Cleared++;
                    clear += r.ClearSeconds;
                }

                if (!double.IsNaN(r.HalfSeconds))
                {
                    s.ReachedHalf++;
                    half += r.HalfSeconds;
                }

                if (!double.IsNaN(r.FloorSeconds))
                {
                    s.ReachedFloor++;
                    floor += r.FloorSeconds;
                }
            }

            var hours = Math.Max(1e-9, seconds / 3600.0);
            var minutes = Math.Max(1e-9, seconds / 60.0);
            s.MeanMinutes = seconds / 60.0 / sessions;
            s.LossesPerHour = losses / hours;
            s.AmbushesPerHour = ambushes / hours;
            s.XpPerMinute = xp / minutes;
            s.GoldPerMinute = gold / minutes;
            s.ClearMinutes = s.Cleared > 0 ? clear / s.Cleared / 60.0 : double.NaN;
            s.MinutesToHalf = s.ReachedHalf > 0 ? half / s.ReachedHalf / 60.0 : double.NaN;
            s.MinutesToFloor = s.ReachedFloor > 0 ? floor / s.ReachedFloor / 60.0 : double.NaN;
            return s;
        }

        private static Raw Run(SimConfig config, SimPlayer player, RegionDefinition region, SessionPolicy policy, int seed)
        {
            var a = config.assumptions;
            var rng = new Random(seed);
            var tuning = FeedTuning.Load();
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            double t = 0;
            Func<DateTime> now = () => start.AddSeconds(t);

            var health = new PlayerHealth(player.TrueMaxHealth, PlayerHealth.DefaultRegenPercentPerInterval,
                PlayerHealth.DefaultRegenIntervalSeconds, now, () => 0);
            var grace = new AmbushGrace(tuning, now);
            grace.LoadState(region.order <= 1 ? a.lifetimeCardsAtStart : 1_000_000, 0, now().Ticks);
            var streak = new NoRiskStreak();
            var pressure = new SwipePressure(tuning, streak);
            var drawer = new RegionFeedDrawer(rng, region.cards, region.typeWeights);
            var gateOpen = false;
            var placer = new BossGatePlacer(rng, new RegionCatalog(new[] { region }), _ => gateOpen);
            var boss = region.boss;
            double bossHp = boss != null ? boss.enemyHealth : 0;
            var bossPerSecond = boss != null ? boss.enemyHealth * (double)boss.bossHpRegenPercentPerHour / 100.0 / 3600.0 : 0;
            var winCache = new Dictionary<(string, int, int), float>();
            var raw = new Raw();
            var max = a.maxSessionMinutes * 60.0;
            var lastT = 0.0;

            EncounterData Draw() => drawer.TryDraw(health.IsAtFloor, out var c, pressure, grace.IsActive) ? c : drawer.DrawAny();

            float WinFraction(EncounterData card, int startHp, int enemyStartHp)
            {
                var key = (card.Id, startHp, enemyStartHp);
                if (!winCache.TryGetValue(key, out var w))
                {
                    var r = BalanceSim.Badge(config, player, card, startHp, enemyStartHp, BalanceSim.Seed(config.seed, "sbadge", player.Name, card.Id, startHp, enemyStartHp));
                    w = r.WinFraction;
                    winCache[key] = w;
                }

                return w;
            }

            while (t < max)
            {
                if (boss != null && bossHp < boss.enemyHealth)
                {
                    bossHp = Math.Min(boss.enemyHealth, bossHp + (t - lastT) * bossPerSecond);
                }

                lastT = t;
                health.Regenerate();
                var card = placer.Next(region, _ => false, Draw);
                if (card == null)
                {
                    break;
                }

                grace.RegisterCardShown();
                var maxHp = health.CurrentMaxHealth;
                var factor = RewardScaling.Factor(health);
                var read = policy == SessionPolicy.Engage ? a.readSeconds : a.skimSeconds;
                var commit = false;
                var enemyStart = card.type == EncounterType.Boss ? (int)Math.Ceiling(bossHp) : 0;
                switch (card.type)
                {
                    case EncounterType.Ambush:
                        commit = true;
                        raw.Ambushes++;
                        break;
                    case EncounterType.Treasure:
                    case EncounterType.Resource:
                        commit = true;
                        break;
                    case EncounterType.Enemy:
                    case EncounterType.Boss:
                        var win = WinFraction(card, maxHp, enemyStart);
                        if (policy == SessionPolicy.Engage)
                        {
                            commit = card.type == EncounterType.Boss
                                ? win >= a.bossAttemptMinWin
                                : WinOddsEstimator.TierFor(win) != WinOddsTier.LongShot;
                        }
                        else
                        {
                            commit = card.type == EncounterType.Enemy && WinOddsEstimator.TierFor(win) == WinOddsTier.Likely;
                        }

                        break;
                }

                if (!commit)
                {
                    pressure.RegisterSwipePast(read);
                    t += read;
                    continue;
                }

                t += read;
                if (card.type == EncounterType.Treasure)
                {
                    t += a.treasureSeconds;
                    raw.Xp += RewardScaling.ScaleAmount(card.baseXpReward, factor);
                    raw.Gold += RewardScaling.ScaleAmount(RewardGenerator.ResolveGoldReward(card.goldReward, card.baseXpReward), factor);
                    streak.OnCommit(card.type);
                    continue;
                }

                if (card.type == EncounterType.Resource)
                {
                    t += card.resourceTimerSeconds + a.resourceOverheadSeconds;
                    streak.OnCommit(card.type);
                    continue;
                }

                var f = BalanceSim.Fight(player, card, maxHp, enemyStart, new Random(rng.Next()));
                t += f.Seconds * a.fightPlaybackScale + a.fightOverheadSeconds;
                pressure.OnCommit(card);
                streak.OnCommit(card.type);
                if (f.Won)
                {
                    raw.Xp += RewardScaling.ScaleAmount(card.baseXpReward, factor);
                    raw.Gold += RewardScaling.ScaleAmount(RewardGenerator.ResolveGoldReward(card.goldReward, card.baseXpReward), factor);
                    if (card.type == EncounterType.Boss)
                    {
                        gateOpen = true;
                        raw.Cleared = true;
                        raw.ClearSeconds = t;
                        break;
                    }
                }
                else
                {
                    raw.Losses++;
                    health.ApplyDefeatPenalty();
                    if (card.type == EncounterType.Boss)
                    {
                        bossHp = Math.Max(1, f.EnemyHpLeft);
                    }

                    if (double.IsNaN(raw.HalfSeconds) && health.CurrentMaxHealth < player.TrueMaxHealth * 0.5)
                    {
                        raw.HalfSeconds = t;
                    }

                    if (double.IsNaN(raw.FloorSeconds) && health.IsAtFloor)
                    {
                        raw.FloorSeconds = t;
                    }
                }
            }

            raw.Seconds = t;
            return raw;
        }
    }
}
