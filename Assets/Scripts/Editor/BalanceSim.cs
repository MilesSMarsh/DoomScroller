using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DoomScroller.Combat;
using DoomScroller.Feed;
using DoomScroller.Inventory;
using DoomScroller.Progression;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace DoomScroller.Editor
{
    public class BalanceSimOptions
    {
        public string LoadoutsPath = "docs/balance/reference-loadouts.json";
        public string RegionId;
        public int Runs = 200;
        public string OutDir;

        // Restricts the fight table to one Enemy/Ambush card (the boss is skipped unless it matches).
        public string CardId;
    }

    public class BalanceSimResult
    {
        public string OutDir;
        public string SummaryPath;
        public string FightsCsvPath;
        public string BossCsvPath;
        public string SessionsCsvPath;
    }

    public class FightRow
    {
        public string Loadout, Region, Card, Type;
        public int HpPercent, StartHp, Runs;
        public double WinRate, MeanSeconds, MeanHpLost, BadgeWin;
        public WinOddsTier Badge;
        public WinOddsTier ActualTier;
        public bool BadgeMatches => Badge == ActualTier;
    }

    public class BossRow
    {
        public string Loadout, Region, Boss;
        public double WinRateFull, MeanDamage, MeanAttempts, KilledWithinCap, KeyChance, KillsForKey, AttemptsForKey;
        public int BossHp;
        public float RegenPercentPerHour;
        public double IntervalMinutes;
    }

    // Headless balance simulation for the analysts (064): fight table, boss table and a
    // simulated feed session per reference loadout and region. Deterministic for a seed.
    // Run via tools/run-balance-sim.sh; logic below is plain C# over the game's own classes.
    public static class BalanceSim
    {
        public static readonly int[] HpPercents = { 100, 80, 50, 20 };

        public static void RunFromCommandLine()
        {
            var code = 0;
            try
            {
                var options = new BalanceSimOptions();
                var args = Environment.GetCommandLineArgs();
                for (var i = 0; i < args.Length - 1; i++)
                {
                    switch (args[i])
                    {
                        case "-balanceRegion": options.RegionId = args[i + 1]; break;
                        case "-balanceRuns": options.Runs = int.Parse(args[i + 1]); break;
                        case "-balanceOut": options.OutDir = args[i + 1]; break;
                        case "-balanceLoadouts": options.LoadoutsPath = args[i + 1]; break;
                        case "-balanceCard": options.CardId = args[i + 1]; break;
                    }
                }

                var result = Run(options);
                Debug.Log("BalanceSim: wrote " + result.SummaryPath);
            }
            catch (Exception e)
            {
                Debug.LogError("BalanceSim failed: " + e);
                code = 1;
            }

            EditorApplication.Exit(code);
        }

        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        public static BalanceSimResult Run(BalanceSimOptions options)
        {
            var path = Path.IsPathRooted(options.LoadoutsPath)
                ? options.LoadoutsPath
                : Path.Combine(ProjectRoot, options.LoadoutsPath);
            var config = SimConfig.Load(path);
            var runs = Math.Max(1, options.Runs);
            var outDir = options.OutDir ?? Path.Combine(ProjectRoot, "docs/balance/sim", DateTime.Now.ToString("yyyyMMdd-HHmmss"));

            var catalog = RegionCatalog.LoadFromResources();
            var regions = catalog.Regions.Where(r => options.RegionId == null || r.regionId == options.RegionId).ToList();
            if (regions.Count == 0)
            {
                throw new InvalidOperationException("No region matches '" + options.RegionId + "'.");
            }

            var fights = new List<FightRow>();
            var bosses = new List<BossRow>();
            var sessions = new List<SessionSummary>();
            foreach (var region in regions)
            {
                foreach (var def in config.loadouts)
                {
                    if (def.regions != null && def.regions.Length > 0 && !def.regions.Contains(region.regionId))
                    {
                        continue;
                    }

                    var build = SimPlayer.Build(def, config);
                    foreach (var card in FightCards(region, options.CardId))
                    {
                        foreach (var pct in HpPercents)
                        {
                            fights.Add(FightCell(config, build, region, card, pct, runs));
                        }
                    }

                    if (region.boss != null && (options.CardId == null || options.CardId == region.boss.Id))
                    {
                        foreach (var pct in HpPercents)
                        {
                            fights.Add(FightCell(config, build, region, region.boss, pct, runs));
                        }

                        bosses.Add(BossCell(config, build, region, runs));
                    }

                    var sessionCount = Math.Max(1, runs / 10);
                    foreach (var policy in new[] { SessionPolicy.Engage, SessionPolicy.Skim })
                    {
                        sessions.Add(BalanceSimSession.Summarize(config, build, region, policy, sessionCount));
                    }
                }
            }

            Directory.CreateDirectory(outDir);
            var result = new BalanceSimResult
            {
                OutDir = outDir,
                SummaryPath = Path.Combine(outDir, "summary.md"),
                FightsCsvPath = Path.Combine(outDir, "fights.csv"),
                BossCsvPath = Path.Combine(outDir, "boss.csv"),
                SessionsCsvPath = Path.Combine(outDir, "sessions.csv")
            };
            File.WriteAllText(result.FightsCsvPath, BalanceSimReport.FightsCsv(fights));
            File.WriteAllText(result.BossCsvPath, BalanceSimReport.BossCsv(bosses));
            File.WriteAllText(result.SessionsCsvPath, BalanceSimReport.SessionsCsv(sessions));
            File.WriteAllText(result.SummaryPath, BalanceSimReport.Summary(config, runs, regions, fights, bosses, sessions));
            return result;
        }

        public static IEnumerable<EncounterData> FightCards(RegionDefinition region, string onlyId)
        {
            return (region.cards ?? new EncounterData[0])
                .Where(c => c != null && (c.type == EncounterType.Enemy || c.type == EncounterType.Ambush))
                .Where(c => onlyId == null || c.Id == onlyId)
                .OrderBy(c => c.Id, StringComparer.Ordinal);
        }

        // Stable seed from a base seed and labels (string.GetHashCode is not stable).
        public static int Seed(int baseSeed, params object[] parts)
        {
            unchecked
            {
                var h = (uint)2166136261 ^ (uint)baseSeed;
                foreach (var part in parts)
                {
                    foreach (var ch in Convert.ToString(part, System.Globalization.CultureInfo.InvariantCulture) + "|")
                    {
                        h = (h ^ ch) * 16777619;
                    }
                }

                return (int)(h & 0x7fffffff);
            }
        }

        public struct FightSample
        {
            public bool Won;
            public float Seconds;
            public int HpLost;
            public int EnemyHpLeft;
        }

        public static FightSample Fight(SimPlayer player, EncounterData card, int startHp, int enemyStartHp, Random rng)
        {
            var sim = CombatResolver.CreateSimulator(player.Loadout, player.Attributes, new GameSettings(), card, startHp, rng,
                enemyStartHp);
            sim.RunUntilDeathOrVictory();
            return new FightSample
            {
                Won = sim.IsEnemyDead,
                Seconds = sim.ElapsedSeconds,
                HpLost = startHp - Math.Max(0, sim.PlayerHp),
                EnemyHpLeft = Math.Max(0, sim.EnemyHp)
            };
        }

        public static WinOddsResult Badge(SimConfig config, SimPlayer player, EncounterData card, int startHp, int enemyStartHp, int seed)
        {
            return WinOddsEstimator.Estimate(player.Loadout, player.Attributes, startHp, card, new Random(seed),
                config.assumptions.badgeRuns, enemyStartHp);
        }

        private static FightRow FightCell(SimConfig config, SimPlayer player, RegionDefinition region, EncounterData card, int pct, int runs)
        {
            var startHp = Math.Max(1, (int)Math.Round(player.TrueMaxHealth * pct / 100.0, MidpointRounding.AwayFromZero));
            var wins = 0;
            double seconds = 0, lost = 0;
            for (var i = 0; i < runs; i++)
            {
                var s = Fight(player, card, startHp, 0, new Random(Seed(config.seed, "fight", player.Name, card.Id, pct, i)));
                wins += s.Won ? 1 : 0;
                seconds += s.Seconds;
                lost += s.HpLost;
            }

            var badge = Badge(config, player, card, startHp, 0, Seed(config.seed, "badge", player.Name, card.Id, pct));
            var winRate = (double)wins / runs;
            return new FightRow
            {
                Loadout = player.Name, Region = region.regionId, Card = card.Id, Type = card.type.ToString(),
                HpPercent = pct, StartHp = startHp, Runs = runs, WinRate = winRate,
                MeanSeconds = seconds / runs, MeanHpLost = lost / runs,
                Badge = badge.Tier, BadgeWin = badge.WinFraction, ActualTier = WinOddsEstimator.TierFor((float)winRate)
            };
        }

        // Damage per attempt from a full-HP boss, then attempts to kill with persistent boss HP
        // (a loss keeps the damage, min 1 HP left), boss regen and the player's own defeat
        // penalty / regen between attempts spaced `bossAttemptIntervalMinutes` apart.
        private static BossRow BossCell(SimConfig config, SimPlayer player, RegionDefinition region, int runs)
        {
            var a = config.assumptions;
            var boss = region.boss;
            var perHour = boss.enemyHealth * (double)boss.bossHpRegenPercentPerHour / 100.0;
            double damage = 0, wins = 0, attemptsTotal = 0, killed = 0, factorTotal = 0;
            for (var i = 0; i < runs; i++)
            {
                var first = Fight(player, boss, player.TrueMaxHealth, 0, new Random(Seed(config.seed, "bossdmg", player.Name, i)));
                damage += boss.enemyHealth - first.EnemyHpLeft;
                wins += first.Won ? 1 : 0;

                var rng = new Random(Seed(config.seed, "bossseq", player.Name, i));
                double clockSeconds = 0;
                var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var health = new PlayerHealth(player.TrueMaxHealth, PlayerHealth.DefaultRegenPercentPerInterval,
                    PlayerHealth.DefaultRegenIntervalSeconds, () => start.AddSeconds(clockSeconds), () => 0);
                double bossHp = boss.enemyHealth;
                var attempts = 0;
                while (attempts < a.bossMaxAttempts)
                {
                    attempts++;
                    health.Regenerate();
                    var factor = RewardScaling.Factor(health);
                    var s = Fight(player, boss, health.CurrentMaxHealth, (int)Math.Ceiling(bossHp), rng);
                    if (s.Won)
                    {
                        killed++;
                        factorTotal += factor;
                        break;
                    }

                    health.ApplyDefeatPenalty();
                    bossHp = Math.Max(1, s.EnemyHpLeft);
                    clockSeconds += a.bossAttemptIntervalMinutes * 60.0;
                    bossHp = Math.Min(boss.enemyHealth, bossHp + a.bossAttemptIntervalMinutes / 60.0 * perHour);
                }

                attemptsTotal += attempts;
            }

            var meanAttempts = attemptsTotal / runs;
            var meanFactor = killed > 0 ? factorTotal / killed : 0;
            var keyChance = boss.keyItem != null ? boss.keyItemDropChance * meanFactor : 0;
            var killsForKey = keyChance > 0 ? 1.0 / keyChance : double.NaN;
            return new BossRow
            {
                Loadout = player.Name, Region = region.regionId, Boss = boss.Id, BossHp = boss.enemyHealth,
                RegenPercentPerHour = boss.bossHpRegenPercentPerHour, IntervalMinutes = a.bossAttemptIntervalMinutes,
                WinRateFull = wins / runs, MeanDamage = damage / runs, MeanAttempts = meanAttempts,
                KilledWithinCap = killed / runs, KeyChance = keyChance, KillsForKey = killsForKey,
                AttemptsForKey = killsForKey * meanAttempts
            };
        }
    }

    // A reference loadout built into the game's own loadout/attribute objects.
    public class SimPlayer
    {
        public string Name;
        public PlayerLoadout Loadout;
        public PlayerAttributes Attributes;
        public int TrueMaxHealth;

        public static SimPlayer Build(SimLoadout def, SimConfig config)
        {
            var items = new List<ItemData>();
            var weaponDefs = Resources.LoadAll<WeaponDefinition>("WeaponDefinitions");
            var equipDefs = Resources.LoadAll<EquipmentDefinition>(EquipmentGenerator.EquipmentDefinitionsResourcesPath);
            var weapons = new List<ItemData>();
            var gear = new List<ItemData>();
            for (var i = 0; i < def.weapons.Length; i++)
            {
                var r = def.weapons[i];
                var d = weaponDefs.FirstOrDefault(w => w.name == r.id || w.weaponName == r.id)
                    ?? throw new InvalidDataException($"{def.name}: unknown weapon '{r.id}'");
                weapons.Add(WeaponGenerator.GenerateFromDefinition(d, Rarity(r), new Random(BalanceSim.Seed(config.seed, "item", def.name, r.id, i))));
            }

            for (var i = 0; i < def.equipment.Length; i++)
            {
                var r = def.equipment[i];
                var d = equipDefs.FirstOrDefault(e => e.name == r.id || e.equipmentName == r.id)
                    ?? throw new InvalidDataException($"{def.name}: unknown equipment '{r.id}'");
                gear.Add(EquipmentGenerator.GenerateFromDefinition(d, Rarity(r), new Random(BalanceSim.Seed(config.seed, "gear", def.name, r.id, i))));
            }

            items.AddRange(weapons);
            items.AddRange(gear);
            var loadout = new PlayerLoadout(items);
            var hands = new[] { EquipmentSlotType.RightHand, EquipmentSlotType.LeftHand };
            for (var i = 0; i < weapons.Count && i < hands.Length; i++)
            {
                loadout.Equip(weapons[i], hands[i]);
            }

            foreach (var g in gear)
            {
                loadout.Equip(g);
            }

            var attributes = new PlayerAttributes();
            attributes.LoadState(new[] { def.constitution, def.agility, def.spirit, def.expertise }, 0);
            var a = config.assumptions;
            return new SimPlayer
            {
                Name = def.name, Loadout = loadout, Attributes = attributes,
                TrueMaxHealth = a.baseMaxHealth + (def.constitution - PlayerAttributes.BaseValue) * a.constitutionHealthPerPoint
            };
        }

        private static ItemRarity Rarity(SimItemRef r) =>
            Enum.TryParse<ItemRarity>(r.rarity, true, out var rarity) ? rarity : ItemRarity.Plain;
    }
}
