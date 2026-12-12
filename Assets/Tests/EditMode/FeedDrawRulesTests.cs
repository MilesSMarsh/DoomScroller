using DoomScroller.Feed;
using DoomScroller.Progression;
using System;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class FeedDrawRulesTests
    {
        // TrueMax 100 -> Floor 20.
        private static PlayerHealth MakeHealth() => new PlayerHealth(100, 10, 30f);

        [Test]
        public void IsAtFloor_FalseAtFullHealth()
        {
            Assert.IsFalse(MakeHealth().IsAtFloor);
        }

        [Test]
        public void IsAtFloor_FalseJustAboveFloor()
        {
            var health = MakeHealth();
            health.LoadState(100, 21, health.LastRegenUtcTicks);
            Assert.IsFalse(health.IsAtFloor);
        }

        [Test]
        public void IsAtFloor_TrueAtFloor()
        {
            var health = MakeHealth();
            health.LoadState(100, 20, health.LastRegenUtcTicks);
            Assert.IsTrue(health.IsAtFloor);
        }

        [Test]
        public void IsAtFloor_TrueAfterRepeatedDefeats()
        {
            var health = MakeHealth();
            for (var i = 0; i < 8; i++)
            {
                health.ApplyDefeatPenalty();
            }

            Assert.IsTrue(health.IsAtFloor);
        }

        [Test]
        public void Ambush_BlockedAtFloor_AllowedAbove()
        {
            Assert.IsFalse(FeedDrawRules.IsDrawable(EncounterType.Ambush, true));
            Assert.IsTrue(FeedDrawRules.IsDrawable(EncounterType.Ambush, false));
        }

        [TestCase(EncounterType.Enemy)]
        [TestCase(EncounterType.Treasure)]
        [TestCase(EncounterType.Resource)]
        [TestCase(EncounterType.Dungeon)]
        [TestCase(EncounterType.WanderingMerchant)]
        [TestCase(EncounterType.Tavern)]
        public void OtherTypes_AllowedAtFloor(EncounterType type)
        {
            Assert.IsTrue(FeedDrawRules.IsDrawable(type, true));
            Assert.IsTrue(FeedDrawRules.IsDrawable(type, false));
        }

        // --- Ambush grace (071) ---

        private static readonly DateTime T0 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        private static AmbushGrace MakeGrace(Func<DateTime> now) =>
            new AmbushGrace(ScriptableObject.CreateInstance<FeedTuning>(), now);

        [Test]
        public void AmbushGrace_NoAmbushUntilBothThresholdsPassed()
        {
            var grace = MakeGrace(() => T0);
            var cards = new[] { MakeCard(EncounterType.Ambush), MakeCard(EncounterType.Enemy) };
            var drawer = new RegionFeedDrawer(new System.Random(7), cards);
            for (var i = 0; i < 30; i++)
            {
                // Session grace (10) is over long before lifetime (30) is.
                Assert.IsTrue(grace.IsActive);
                Assert.IsTrue(drawer.TryDraw(false, out var card, null, grace.IsActive));
                Assert.AreNotEqual(EncounterType.Ambush, card.type);
                grace.RegisterCardShown();
            }

            Assert.IsFalse(grace.IsActive);
            var ambush = 0;
            for (var i = 0; i < 100; i++)
            {
                drawer.TryDraw(false, out var card, null, grace.IsActive);
                ambush += card.type == EncounterType.Ambush ? 1 : 0;
            }

            Assert.Greater(ambush, 0);
        }

        [Test]
        public void AmbushGrace_SessionGraceAppliesToOldAccountUntilTenCards()
        {
            var now = T0;
            var grace = MakeGrace(() => now);
            Assert.AreEqual(0, grace.LifetimeCardsShown); // a brand-new game, not an old save
            grace.LoadState(30, 9, T0.Ticks);
            Assert.IsTrue(grace.IsActive);
            grace.RegisterCardShown();
            Assert.IsFalse(grace.IsActive);
        }

        [Test]
        public void AmbushGrace_ReopenAt59MinutesContinues_At60Restarts()
        {
            var now = T0.AddMinutes(59);
            var grace = MakeGrace(() => now);
            grace.LoadState(40, 12, T0.Ticks);
            Assert.AreEqual(12, grace.SessionCardsShown);
            Assert.AreEqual(T0.Ticks, grace.SessionStartedUtcTicks);

            now = T0.AddMinutes(60);
            grace.LoadState(40, 12, T0.Ticks);
            Assert.AreEqual(0, grace.SessionCardsShown);
            Assert.AreEqual(now.Ticks, grace.SessionStartedUtcTicks);
            Assert.AreEqual(40, grace.LifetimeCardsShown);
        }

        [Test]
        public void AmbushGrace_OldSaveDefaultsAndRoundTrips()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"gold\":5}");
            Assert.AreEqual(30, old.lifetimeCardsShown);
            Assert.AreEqual(0, old.sessionGraceStartedUtc);
            var grace = MakeGrace(() => T0);
            grace.LoadState(old.lifetimeCardsShown, old.sessionCardsShown, old.sessionGraceStartedUtc);
            Assert.AreEqual(T0.Ticks, grace.SessionStartedUtcTicks);

            var data = new SaveData { lifetimeCardsShown = 4, sessionCardsShown = 3, sessionGraceStartedUtc = T0.Ticks };
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(4, loaded.lifetimeCardsShown);
            Assert.AreEqual(3, loaded.sessionCardsShown);
            Assert.AreEqual(T0.Ticks, loaded.sessionGraceStartedUtc);
        }

        private static EncounterData MakeCard(EncounterType type)
        {
            var c = ScriptableObject.CreateInstance<EncounterData>();
            c.type = type;
            return c;
        }
    }
}
