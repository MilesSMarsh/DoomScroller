using System.IO;
using System.Linq;
using DoomScroller.Editor;
using DoomScroller.Feed;
using NUnit.Framework;

namespace DoomScroller.Tests
{
    public class BalanceSimTests
    {
        [Test]
        public void Run_OneCardTenRuns_WritesSummaryAndCsvsWithExpectedShape()
        {
            var catalog = RegionCatalog.LoadFromResources();
            var region = catalog.First;
            var card = BalanceSim.FightCards(region, null).First();
            var loadouts = SimConfig.Load(Path.Combine(BalanceSim.ProjectRoot, "docs/balance/reference-loadouts.json"));
            var outDir = Path.Combine(Path.GetTempPath(), "balance-sim-test-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var result = BalanceSim.Run(new BalanceSimOptions
                {
                    RegionId = region.regionId, Runs = 10, OutDir = outDir, CardId = card.Id
                });

                var summary = File.ReadAllText(result.SummaryPath);
                StringAssert.Contains("## Region: " + region.regionId, summary);
                StringAssert.Contains("### Sessions", summary);

                // One row per loadout x HP level (the boss is skipped by the card filter).
                var fights = File.ReadAllLines(result.FightsCsvPath);
                Assert.AreEqual(1 + loadouts.loadouts.Length * BalanceSim.HpPercents.Length, fights.Length);
                Assert.IsTrue(fights.Skip(1).All(l => l.Contains("," + card.Id + ",")));

                // One row per loadout x policy (engage, skim).
                Assert.AreEqual(1 + loadouts.loadouts.Length * 2, File.ReadAllLines(result.SessionsCsvPath).Length);
            }
            finally
            {
                if (Directory.Exists(outDir))
                {
                    Directory.Delete(outDir, true);
                }
            }
        }
    }
}
