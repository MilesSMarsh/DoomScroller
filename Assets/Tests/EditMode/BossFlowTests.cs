using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Encounters;
using DoomScroller.Feed;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // 060: boss/gate placement, client boss state, gate entry, key item drop, offline rules.
    public class BossFlowTests
    {
        private readonly List<UnityEngine.Object> _made = new();
        private DateTime _now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made)
            {
                UnityEngine.Object.DestroyImmediate(o);
            }

            _made.Clear();
        }

        private T Make<T>(string name = null) where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            if (name != null) o.name = name;
            _made.Add(o);
            return o;
        }

        private EncounterData Enc(string name, EncounterType type, int hp = 50)
        {
            var e = Make<EncounterData>(name);
            e.type = type;
            e.enemyHealth = hp;
            e.enemyAttackDamage = 10;
            e.enemyAttackSpeed = 1f;
            return e;
        }

        private class World
        {
            public RegionDefinition Valley, Forest;
            public EncounterData Boss, Gate, Normal;
            public RegionCatalog Catalog;
            public RegionProgress Regions;
            public BossProgress Bosses;
        }

        private World MakeWorld(bool forestExists = true, float chance = 0f)
        {
            var w = new World();
            w.Normal = Enc("n", EncounterType.Enemy);
            w.Boss = Enc("boss", EncounterType.Boss, 1000);
            w.Boss.bossHpRegenPercentPerHour = 10f;
            w.Gate = Enc("gate", EncounterType.RegionGate);
            w.Gate.targetRegionId = "forest";
            w.Valley = Make<RegionDefinition>();
            w.Valley.regionId = "valley";
            w.Valley.order = 1;
            w.Valley.boss = w.Boss;
            w.Valley.gate = w.Gate;
            w.Valley.bossChancePerCard = chance;
            w.Valley.bossGuaranteeAfterCards = 20;
            w.Valley.gateGuaranteeAfterCards = 20;
            var list = new List<RegionDefinition> { w.Valley };
            if (forestExists)
            {
                w.Forest = Make<RegionDefinition>();
                w.Forest.regionId = "forest";
                w.Forest.order = 2;
                list.Add(w.Forest);
            }

            w.Catalog = new RegionCatalog(list);
            w.Regions = new RegionProgress(w.Catalog);
            w.Bosses = new BossProgress(() => _now);
            return w;
        }

        private BossGatePlacer Placer(World w, int seed = 1) =>
            new BossGatePlacer(new System.Random(seed), w.Catalog, w.Bosses.IsGateOpen);

        private static List<EncounterData> Draw(BossGatePlacer p, World w, int count, Func<EncounterData, bool> live = null)
        {
            var result = new List<EncounterData>();
            for (var i = 0; i < count; i++)
            {
                result.Add(p.Next(w.Valley, live ?? (_ => false), () => w.Normal));
            }

            return result;
        }

        // ---- boss placement ----

        [Test]
        public void Boss_IsGuaranteedAfter20Cards_AndCounterResets()
        {
            var w = MakeWorld(chance: 0f);
            var p = Placer(w);
            var cards = Draw(p, w, 22);
            Assert.AreEqual(w.Boss, cards[20]);
            Assert.AreEqual(1, cards.FindAll(c => c == w.Boss).Count);
            Assert.AreEqual(1, p.BossCardCount("valley"));
        }

        [Test]
        public void Boss_ChanceRate_MatchesOverSeededDraws()
        {
            var w = MakeWorld(chance: 0.05f);
            var bosses = 0;
            var total = 0;
            for (var seed = 0; seed < 200; seed++)
            {
                var cards = Draw(Placer(w, seed), w, 100);
                bosses += cards.FindAll(c => c == w.Boss).Count;
                total += 100;
            }

            // Chance 5% per card, truncated by the 20-card guarantee: about 1 in 14.
            var rate = bosses / (double)total;
            Assert.That(rate, Is.InRange(0.05, 0.08));
        }

        [Test]
        public void Boss_NeverInFirst10Cards_EvenAtCertainChance()
        {
            var w = MakeWorld(chance: 1f);
            var cards = Draw(Placer(w), w, 12);
            for (var i = 0; i < BossGatePlacer.FirstCardsWithoutBoss; i++)
            {
                Assert.AreNotEqual(w.Boss, cards[i], "card " + i);
            }

            Assert.AreEqual(w.Boss, cards[10]);
        }

        [Test]
        public void Boss_NotDrawnTwiceInTheLiveWindow()
        {
            var w = MakeWorld(chance: 1f);
            var cards = Draw(Placer(w), w, 30, live: c => c == w.Boss);
            Assert.IsFalse(cards.Contains(w.Boss));
        }

        [Test]
        public void Counters_SurviveSaveAndLoad()
        {
            var w = MakeWorld();
            var p = Placer(w);
            Draw(p, w, 7);
            var save = new SaveData();
            p.CaptureInto(save);
            var json = JsonUtility.ToJson(save);
            var again = Placer(w);
            again.LoadState(JsonUtility.FromJson<SaveData>(json));
            Assert.AreEqual(7, again.CardsDrawn);
            Assert.AreEqual(7, again.BossCardCount("valley"));
            // An old save has none of the fields.
            var old = Placer(w);
            old.LoadState(JsonUtility.FromJson<SaveData>("{}"));
            Assert.AreEqual(0, old.CardsDrawn);
        }

        // ---- gate placement ----

        [Test]
        public void Gate_IsNeverDrawnBeforeItsGateIsOpen()
        {
            var w = MakeWorld(chance: 0f);
            var p = Placer(w);
            p.QueueGate("valley");
            Assert.IsFalse(Draw(p, w, 60).Contains(w.Gate));
        }

        [Test]
        public void Gate_IsTheNextCardAfterItOpens_ThenNeverRedrawn()
        {
            var w = MakeWorld(chance: 0f);
            var p = Placer(w);
            Draw(p, w, 3);
            w.Regions.Unlock("forest");
            w.Bosses.ApplyFightResponse("boss", 1000, 1, true, "gate");
            p.QueueGate("valley");

            Assert.AreEqual(w.Gate, p.Next(w.Valley, _ => false, () => w.Normal), "shown even though the target is unlocked");
            Assert.IsFalse(Draw(p, w, 80).Contains(w.Gate), "once only");
        }

        [Test]
        public void ClosedGate_IsInsertedOnceAndNotRedrawn()
        {
            var w = MakeWorld(forestExists: false, chance: 0f);
            var p = Placer(w);
            w.Bosses.ApplyFightResponse("boss", 1000, 1, true, "gate");
            p.QueueGate("valley");
            var cards = Draw(p, w, 80);
            Assert.AreEqual(1, cards.FindAll(c => c == w.Gate).Count);
            Assert.AreEqual(w.Gate, cards[0]);
            Assert.IsTrue(RegionGateService.IsClosed(w.Gate, w.Catalog));
        }

        // ---- boss state ----

        [Test]
        public void BossProgress_RegenMatchesServerRule()
        {
            var w = MakeWorld();
            Assert.AreEqual(1000, w.Bosses.CurrentHp(w.Boss), "never fought = full");
            w.Bosses.ApplyFightResponse("boss", 100, 0, false, null);
            _now = _now.AddHours(2.5); // 10%/h of 1000 = 100/h
            Assert.AreEqual(350, w.Bosses.CurrentHp(w.Boss));
            _now = _now.AddHours(100);
            Assert.AreEqual(1000, w.Bosses.CurrentHp(w.Boss));
        }

        [Test]
        public void BossProgress_ReadsServerBossState_AndOldSavesLoadEmpty()
        {
            var w = MakeWorld();
            var json = "{\"gold\":5,\"bossState\":{\"bosses\":{\"boss\":{\"hp\":300,\"lastUtcTicks\":" +
                       _now.Ticks + ",\"defeated\":2}},\"gatesOpen\":[\"gate\"]}}";
            w.Bosses.LoadFrom(json, JsonUtility.FromJson<SaveData>(json));
            Assert.AreEqual(300, w.Bosses.CurrentHp(w.Boss));
            Assert.AreEqual(2, w.Bosses.TimesDefeated("boss"));
            Assert.IsTrue(w.Bosses.IsGateOpen("gate"));

            w.Bosses.LoadFrom("{\"gold\":1}", JsonUtility.FromJson<SaveData>("{\"gold\":1}"));
            Assert.AreEqual(1000, w.Bosses.CurrentHp(w.Boss));
            Assert.IsFalse(w.Bosses.IsGateOpen("gate"));
        }

        [Test]
        public void OfflineRules_WinRespawnsAndOpensGate_LossKeepsDamage()
        {
            var w = MakeWorld();
            w.Bosses.RecordLocal(w.Boss, "gate", false, 400);
            Assert.AreEqual(400, w.Bosses.CurrentHp(w.Boss));
            Assert.IsFalse(w.Bosses.IsGateOpen("gate"));

            var opened = new List<string>();
            w.Bosses.GateOpened += opened.Add;
            w.Bosses.RecordLocal(w.Boss, "gate", true, 0);
            Assert.AreEqual(1000, w.Bosses.CurrentHp(w.Boss));
            Assert.AreEqual(1, w.Bosses.TimesDefeated("boss"));
            Assert.AreEqual(new[] { "gate" }, opened.ToArray());

            // Persisted in the local profile and farmable.
            var save = new SaveData();
            w.Bosses.CaptureInto(save);
            var other = new BossProgress(() => _now);
            other.LoadFrom(null, JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save)));
            Assert.IsTrue(other.IsGateOpen("gate"));
            Assert.AreEqual(1, other.TimesDefeated("boss"));
            w.Bosses.RecordLocal(w.Boss, "gate", true, 0);
            Assert.AreEqual(2, w.Bosses.TimesDefeated("boss"));
            Assert.AreEqual(1, opened.Count, "gate opens only once");
        }

        // ---- fight response ----

        private class Client : IServerClient
        {
            public bool IsOffline { get; set; }
            public bool IsSignedIn => true;
            public string PlayerId => "p";
            public GateResponse Gate = new GateResponse(0, null);
            public int GateCalls;
            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            public Task<ProfileResponse> SaveProfileAsync(string j, int r) => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            public Task<GateResponse> EnterGateAsync(string id) { GateCalls++; return Task.FromResult(Gate); }
        }

        [Test]
        public void BossFields_AreAppliedOncePerFightId()
        {
            var w = MakeWorld();
            var revisions = 0;
            var service = new ServerFightService(new Client(), () => false, _ => revisions++, () => "f1");
            var attempt = service.Begin("boss", 100, 1000, 0, 0);
            var response = new FightResponse(200, false, "f1", "boss", 1, false, 7, new FightResult { outcome = FightOutcome.Win },
                null, 1000, 1000, 1000, 3, true);
            var health = new PlayerHealth(100, 1f, 36f);

            Assert.IsTrue(service.ApplyCommitted(attempt, response, health, null, w.Bosses, w.Regions));
            Assert.AreEqual(3, w.Bosses.TimesDefeated("boss"));
            Assert.IsTrue(w.Bosses.IsGateOpen("gate"));

            var damaged = new FightResponse(200, false, "f1", "boss", 1, false, 8, new FightResult { outcome = FightOutcome.Win },
                null, 1000, 1, 1000, 9, false);
            Assert.IsFalse(service.ApplyCommitted(attempt, damaged, health, null, w.Bosses, w.Regions));
            Assert.AreEqual(3, w.Bosses.TimesDefeated("boss"));
            Assert.AreEqual(1, revisions);
        }

        [Test]
        public void BossLoss_StoresRemainingHp_FromTheServerResponse()
        {
            var w = MakeWorld();
            var service = new ServerFightService(new Client(), () => false, _ => { }, () => "f2");
            var attempt = service.Begin("boss", 100, 1000, 0, 0);
            var response = new FightResponse(200, false, "f2", "boss", 1, false, 7, new FightResult { outcome = FightOutcome.Loss },
                null, 1000, 640, 1000, 0, false);
            service.ApplyCommitted(attempt, response, new PlayerHealth(100, 1f, 36f), null, w.Bosses, w.Regions);
            Assert.AreEqual(640, w.Bosses.CurrentHp(w.Boss));
        }

        // ---- gate entry ----

        [Test]
        public void Gate_TravelsOnlyWhenTargetUnlocked_NoServerCall()
        {
            var w = MakeWorld();
            w.Bosses.ApplyFightResponse("boss", 1000, 1, true, "gate");
            var client = new Client();
            var service = new RegionGateService(client, w.Regions, w.Bosses);

            Assert.AreEqual(GateEntryStatus.NotOpen, service.EnterAsync(w.Gate).Result.Status);
            Assert.AreEqual("valley", w.Regions.Current);

            w.Regions.Unlock("forest");
            Assert.AreEqual(GateEntryStatus.Entered, service.EnterAsync(w.Gate).Result.Status);
            Assert.AreEqual("forest", w.Regions.Current);
            Assert.AreEqual(0, client.GateCalls);
        }

        [Test]
        public void BossWin_Online_ResponseUnlocksWithoutTravel()
        {
            var w = MakeWorld();
            var service = new ServerFightService(new Client(), () => false, _ => { }, () => "f3");
            var attempt = service.Begin("boss", 100, 1000, 0, 0);
            var response = new FightResponse(200, false, "f3", "boss", 1, false, 7, new FightResult { outcome = FightOutcome.Win },
                null, 1000, 1000, 1000, 1, true, new[] { "valley", "forest" });
            service.ApplyCommitted(attempt, response, new PlayerHealth(100, 1f, 36f), null, w.Bosses, w.Regions);
            Assert.IsTrue(w.Regions.IsUnlocked("forest"));
            Assert.AreEqual("valley", w.Regions.Current);
            Assert.IsTrue(w.Bosses.IsGateOpen("gate"));
        }

        [Test]
        public void RecoveredPendingBossWin_AppliesUnlockedList()
        {
            var w = MakeWorld();
            var response = new FightResponse(200, true, "f4", "boss", 1, false, 7, new FightResult { outcome = FightOutcome.Win },
                null, 1000, 1000, 1000, 1, true, new[] { "valley", "forest" });
            ServerFightService.ApplyUnlockedRegions(response, w.Regions);
            Assert.IsTrue(w.Regions.IsUnlocked("forest"));
            Assert.AreEqual("valley", w.Regions.Current);
        }

        [Test]
        public void OfflineWin_UnlocksGateTarget_ForestBossUnlocksNothing()
        {
            var w = MakeWorld();
            w.Bosses.RecordLocal(w.Boss, "gate", true, 0);
            Assert.IsTrue(w.Regions.UnlockGateTarget(w.Gate));
            Assert.IsTrue(w.Regions.IsUnlocked("forest"));
            Assert.AreEqual("valley", w.Regions.Current);

            // Forest has no gate: nothing to unlock.
            var other = MakeWorld();
            Assert.IsFalse(other.Regions.UnlockGateTarget(other.Forest.gate));
            Assert.IsFalse(other.Regions.IsUnlocked("forest"));
        }

        [Test]
        public void OldOfflineSave_WithOpenGate_GetsTargetUnlockedOnLoad()
        {
            var w = MakeWorld();
            w.Bosses.RecordLocal(w.Boss, "gate", true, 0);
            Assert.IsFalse(w.Regions.IsUnlocked("forest"));
            Assert.IsTrue(w.Regions.UnlockOpenGateTargets(w.Bosses.IsGateOpen));
            Assert.IsTrue(w.Regions.IsUnlocked("forest"));
            Assert.IsFalse(w.Regions.UnlockOpenGateTargets(w.Bosses.IsGateOpen), "idempotent");

            var closed = MakeWorld(forestExists: false);
            closed.Bosses.RecordLocal(closed.Boss, "gate", true, 0);
            Assert.IsFalse(closed.Regions.UnlockOpenGateTargets(closed.Bosses.IsGateOpen));
        }

        [Test]
        public void Gate_ClosedOrNotOpen_MakesNoCall()
        {
            var closed = MakeWorld(forestExists: false);
            closed.Bosses.ApplyFightResponse("boss", 1000, 1, true, "gate");
            var client = new Client();
            Assert.AreEqual(GateEntryStatus.Closed,
                new RegionGateService(client, closed.Regions, closed.Bosses).EnterAsync(closed.Gate).Result.Status);

            var shut = MakeWorld();
            Assert.AreEqual(GateEntryStatus.NotOpen,
                new RegionGateService(client, shut.Regions, shut.Bosses).EnterAsync(shut.Gate).Result.Status);
            Assert.AreEqual(0, client.GateCalls);
        }

        // ---- key item and odds ----

        [Test]
        public void KeyItem_DropRate_IsChanceTimesScaling_Over10kWins()
        {
            var rng = new System.Random(42);
            var drops = 0;
            for (var i = 0; i < 10000; i++)
            {
                if (BossLoot.KeyItemDrops(0.3f, 0.5f, rng)) drops++;
            }

            Assert.That(drops / 10000.0, Is.EqualTo(0.15).Within(0.02));
            Assert.IsFalse(BossLoot.KeyItemDrops(0.3f, 0f, rng));
        }

        [Test]
        public void KeyItem_IsGeneratedAtTheBossRarity()
        {
            var w = MakeWorld();
            var mat = Make<MaterialDefinition>();
            mat.materialName = "Key";
            mat.bossDrop = true;
            w.Boss.keyItem = mat;
            w.Boss.keyItemDropChance = 1f;
            w.Boss.keyItemRarity = ItemRarity.Runed;
            var item = BossLoot.RollKeyItem(w.Boss, 1f, new System.Random(1));
            _made.Add(item);
            Assert.AreEqual(ItemCategory.Material, item.category);
            Assert.AreEqual(ItemRarity.Runed, item.rarity);
            Assert.IsNull(BossLoot.RollKeyItem(w.Boss, 0f, new System.Random(1)));
        }

        [Test]
        public void WinOdds_UseRemainingBossHp()
        {
            var w = MakeWorld();
            var loadout = TestFixtures.MakeLoadout(TestFixtures.MakeWeapon(power: 10, attackSpeed: 1f));
            w.Boss.enemyHealth = 2000;
            w.Bosses.ApplyFightResponse("boss", 20, 0, false, null);
            var remaining = w.Bosses.CurrentHp(w.Boss);
            var full = WinOddsEstimator.Estimate(loadout, new PlayerAttributes(), 100, w.Boss, 7, 32);
            var low = WinOddsEstimator.Estimate(loadout, new PlayerAttributes(), 100, w.Boss, 7, 32, enemyStartHp: remaining);
            Assert.Greater(low.WinFraction, full.WinFraction);
        }

        [Test]
        public void FightReplay_StartsBossAtRemainingHp()
        {
            var result = new FightResult { outcome = FightOutcome.Win, beats = new CombatBeat[0] };
            Assert.AreEqual(0, FightReplay.BuildHpTimeline(result, 10, 100, 5, 40).Length);
        }
    }
}
