using System;
using DoomScroller.CombatCore;
using DoomScroller.Encounters;
using DoomScroller.Progression;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class RewardScalingAndLossTests
    {
        private static PlayerHealth Health(int trueMax, Func<DateTime> now = null)
        {
            return new PlayerHealth(trueMax, 1f, 36f, now, () => 0.0);
        }

        [Test]
        public void Penalty_Sequence_GoesTenPercentToTheFloor()
        {
            var h = Health(100);
            var expected = new[] { 90, 80, 70, 60, 50, 40, 30, 20 };
            foreach (var e in expected)
            {
                h.ApplyDefeatPenalty();
                Assert.AreEqual(e, h.CurrentMaxHealth);
            }
        }

        [Test]
        public void Penalty_AtFloor_ChangesNothing_AndDoesNotNotify()
        {
            var h = Health(100);
            for (var i = 0; i < 8; i++) h.ApplyDefeatPenalty();
            var fired = 0;
            h.Changed += () => fired++;
            h.ApplyDefeatPenalty();
            Assert.AreEqual(20, h.CurrentMaxHealth);
            Assert.AreEqual(0, fired);
        }

        [TestCase(125, 12)] // 12.5 -> half-to-even
        [TestCase(135, 14)] // 13.5 -> 14
        [TestCase(137, 14)]
        [TestCase(100, 10)]
        public void PenaltyFor_RoundsHalfToEven(int trueMax, int expected)
        {
            Assert.AreEqual(expected, PlayerHealth.DefeatPenaltyFor(trueMax));
        }

        [Test]
        public void Regen_OnePercentPer36s_FullRecoveryFromFloorTakes48Minutes()
        {
            foreach (var trueMax in new[] { 100, 137, 1000 })
            {
                var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var h = Health(trueMax, () => now);
                for (var i = 0; i < 8; i++) h.ApplyDefeatPenalty();
                now = now.AddSeconds(48 * 60 - 36 * 2);
                h.Regenerate();
                Assert.Less(h.CurrentMaxHealth, trueMax, "not full early for " + trueMax);
                now = now.AddSeconds(36 * 3);
                h.Regenerate();
                Assert.AreEqual(trueMax, h.CurrentMaxHealth, "full by 48 min +-1 interval for " + trueMax);
            }
        }

        [Test]
        public void Regen_ClockAdvancesOnlyByPaidIntervals()
        {
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var h = Health(137, () => now);
            h.ApplyDefeatPenalty(); // 137 - 14 = 123
            var before = h.LastRegenUtcTicks;
            now = now.AddSeconds(36); // 1.37 HP -> 1 paid, partial kept
            h.Regenerate();
            Assert.AreEqual(124, h.CurrentMaxHealth);
            Assert.AreEqual(before + TimeSpan.FromSeconds(36).Ticks, h.LastRegenUtcTicks);
            now = now.AddSeconds(36); // 2 intervals total = 2.74 -> 2 paid
            h.Regenerate();
            Assert.AreEqual(125, h.CurrentMaxHealth);
        }

        [Test]
        public void RecoveredStartHp_AddsBackTenPercent()
        {
            var h = Health(100);
            h.ApplyDefeatPenalty();
            Assert.AreEqual(100, ServerFightService.RecoveredStartHp(h, new FightResult { outcome = FightOutcome.Loss }));
        }

        [TestCase(90, 100, 0.9f)]
        [TestCase(20, 100, 0.2f)]
        [TestCase(100, 100, 1f)]
        [TestCase(5, 0, 1f)]
        public void Factor_IsCurrentOverTrue(int cur, int max, float expected)
        {
            Assert.AreEqual(expected, RewardScaling.Factor(cur, max), 1e-5f);
        }

        [Test]
        public void ScaleAmount_ScalesXpAndGold()
        {
            Assert.AreEqual(90, RewardScaling.ScaleAmount(100, 0.9f));
            Assert.AreEqual(10, RewardScaling.ScaleAmount(50, 0.2f));
            Assert.AreEqual(0, RewardScaling.ScaleAmount(0, 0.5f));
        }

        [TestCase(0.9f)]
        [TestCase(0.5f)]
        [TestCase(0.2f)]
        public void KeepItems_RateMatchesFactor(float factor)
        {
            var rng = new System.Random(1234);
            var items = new int[10000];
            var kept = RewardScaling.KeepItems(items, factor, rng).Length;
            Assert.AreEqual(factor, kept / 10000f, 0.02f);
            Assert.AreEqual(factor, RewardScaling.KeepCount(10000, factor, new System.Random(99)) / 10000f, 0.02f);
        }

        [Test]
        public void KeepItems_FullFactor_KeepsAll()
        {
            Assert.AreEqual(5, RewardScaling.KeepItems(new int[5], 1f, new System.Random(1)).Length);
        }
    }
}
