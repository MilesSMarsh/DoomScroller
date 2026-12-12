using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using DoomScroller.Feed;

namespace DoomScroller.Editor
{
    // Formats the balance sim's rows as summary.md (one set of tables per region) and CSV.
    public static class BalanceSimReport
    {
        private static string N(double v, string f = "0.0") =>
            double.IsNaN(v) || double.IsInfinity(v) ? "-" : v.ToString(f, CultureInfo.InvariantCulture);

        private static string P(double v) => N(v * 100, "0") + "%";

        public static string FightsCsv(List<FightRow> rows)
        {
            var sb = new StringBuilder("loadout,region,card,type,hpPercent,startHp,runs,winRate,meanSeconds,meanHpLost,badgeTier,badgeWin,actualTier,badgeMatches\n");
            foreach (var r in rows)
            {
                sb.Append($"{r.Loadout},{r.Region},{r.Card},{r.Type},{r.HpPercent},{r.StartHp},{r.Runs},{N(r.WinRate, "0.000")},{N(r.MeanSeconds, "0.00")},{N(r.MeanHpLost, "0.00")},{r.Badge},{N(r.BadgeWin, "0.000")},{r.ActualTier},{r.BadgeMatches}\n");
            }

            return sb.ToString();
        }

        public static string BossCsv(List<BossRow> rows)
        {
            var sb = new StringBuilder("loadout,region,boss,bossHp,regenPercentPerHour,attemptIntervalMinutes,winRateFull,meanDamagePerAttempt,meanAttemptsToKill,killedWithinCap,keyChance,killsForKey,attemptsForKey\n");
            foreach (var r in rows)
            {
                sb.Append($"{r.Loadout},{r.Region},{r.Boss},{r.BossHp},{N(r.RegenPercentPerHour)},{N(r.IntervalMinutes)},{N(r.WinRateFull, "0.000")},{N(r.MeanDamage)},{N(r.MeanAttempts, "0.00")},{N(r.KilledWithinCap, "0.000")},{N(r.KeyChance, "0.000")},{N(r.KillsForKey, "0.00")},{N(r.AttemptsForKey, "0.00")}\n");
            }

            return sb.ToString();
        }

        public static string SessionsCsv(List<SessionSummary> rows)
        {
            var sb = new StringBuilder("loadout,region,policy,sessions,cleared,meanMinutes,minutesToHalfHp,reachedHalf,minutesToFloor,reachedFloor,clearMinutes,lossesPerHour,ambushesPerHour,xpPerMinute,goldPerMinute\n");
            foreach (var r in rows)
            {
                sb.Append($"{r.Loadout},{r.Region},{r.Policy},{r.Sessions},{r.Cleared},{N(r.MeanMinutes)},{N(r.MinutesToHalf)},{r.ReachedHalf},{N(r.MinutesToFloor)},{r.ReachedFloor},{N(r.ClearMinutes)},{N(r.LossesPerHour)},{N(r.AmbushesPerHour)},{N(r.XpPerMinute)},{N(r.GoldPerMinute)}\n");
            }

            return sb.ToString();
        }

        public static string Summary(SimConfig config, int runs, List<RegionDefinition> regions, List<FightRow> fights,
            List<BossRow> bosses, List<SessionSummary> sessions)
        {
            var a = config.assumptions;
            var sb = new StringBuilder();
            sb.Append("# Balance sim summary\n\n");
            sb.Append($"Seed {config.seed}, {runs} runs per fight cell, {Math.Max(1, runs / 10)} sessions per loadout/region/policy. Per-card rows: fights.csv; boss.csv; sessions.csv.\n\n");
            sb.Append($"Assumptions: read {N(a.readSeconds)}s / skim {N(a.skimSeconds)}s per card, fight = sim seconds x {N(a.fightPlaybackScale)} + {N(a.fightOverheadSeconds)}s, treasure {N(a.treasureSeconds)}s, session cap {N(a.maxSessionMinutes, "0")} min, boss attempts {N(a.bossAttemptIntervalMinutes)} min apart. Resource cards pay materials only (no XP/gold counted). Engage = fight everything not a Long Shot, boss at badge win >= {P(a.bossAttemptMinWin)}; Skim = Likely fights and Treasure/Resource only, never the boss.\n\n");

            foreach (var region in regions)
            {
                var rf = fights.Where(r => r.Region == region.regionId).ToList();
                var rb = bosses.Where(r => r.Region == region.regionId).ToList();
                var rs = sessions.Where(r => r.Region == region.regionId).ToList();
                sb.Append($"## Region: {region.regionId}\n\n");

                sb.Append("### Fights (Enemy/Ambush cards, mean over cards) by player HP\n\n");
                sb.Append("| Loadout | HP | Win rate | Fight s | HP lost | Badge = actual tier |\n|---|---|---|---|---|---|\n");
                foreach (var g in rf.Where(r => r.Type != "Boss").GroupBy(r => (r.Loadout, r.HpPercent)))
                {
                    var list = g.ToList();
                    sb.Append($"| {g.Key.Loadout} | {g.Key.HpPercent}% | {P(list.Average(r => r.WinRate))} | {N(list.Average(r => r.MeanSeconds))} | {N(list.Average(r => r.MeanHpLost))} | {P(list.Count(r => r.BadgeMatches) / (double)list.Count)} ({list.Count} cards) |\n");
                }

                var bossFights = rf.Where(r => r.Type == "Boss").ToList();
                if (bossFights.Count > 0)
                {
                    sb.Append("\n### Boss fight from full boss HP by player HP\n\n| Loadout | HP | Win rate | Fight s | HP lost | Badge win | Badge ok |\n|---|---|---|---|---|---|---|\n");
                    foreach (var r in bossFights)
                    {
                        sb.Append($"| {r.Loadout} | {r.HpPercent}% | {P(r.WinRate)} | {N(r.MeanSeconds)} | {N(r.MeanHpLost)} | {P(r.BadgeWin)} | {(r.BadgeMatches ? "yes" : "no")} |\n");
                    }
                }

                if (rb.Count > 0)
                {
                    sb.Append("\n### Boss attempts\n\n| Loadout | Boss HP | Regen %/h | Damage per attempt | Attempts to kill | Killed in cap | Key chance | Kills for key | Attempts for key |\n|---|---|---|---|---|---|---|---|---|\n");
                    foreach (var r in rb)
                    {
                        sb.Append($"| {r.Loadout} | {r.BossHp} | {N(r.RegenPercentPerHour)} | {N(r.MeanDamage, "0")} | {N(r.MeanAttempts)} | {P(r.KilledWithinCap)} | {P(r.KeyChance)} | {N(r.KillsForKey)} | {N(r.AttemptsForKey)} |\n");
                    }
                }

                sb.Append("\n### Sessions (minutes; \"-\" = never; counts are sessions that got there)\n\n");
                sb.Append("| Loadout | Policy | Max HP < 50% | Floor | Losses/h | Ambushes/h | XP/min | Gold/min | Region clear |\n|---|---|---|---|---|---|---|---|---|\n");
                foreach (var r in rs)
                {
                    sb.Append($"| {r.Loadout} | {r.Policy} | {N(r.MinutesToHalf)} ({r.ReachedHalf}/{r.Sessions}) | {N(r.MinutesToFloor)} ({r.ReachedFloor}/{r.Sessions}) | {N(r.LossesPerHour)} | {N(r.AmbushesPerHour)} | {N(r.XpPerMinute)} | {N(r.GoldPerMinute)} | {N(r.ClearMinutes)} ({r.Cleared}/{r.Sessions}) |\n");
                }

                sb.Append('\n');
            }

            return sb.ToString();
        }
    }
}
