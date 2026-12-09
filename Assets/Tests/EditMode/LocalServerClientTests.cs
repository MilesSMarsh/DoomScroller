using System;
using DoomScroller.Encounters;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DoomScroller.Tests.EditMode
{
    public class LocalServerClientTests
    {
        class MemoryStore : ILocalProfileStore
        {
            public string Json { get; set; }
            public int Revision { get; set; }
            public bool ThrowOnWrite;
            public void Write(string json, int revision)
            {
                if (ThrowOnWrite) throw new InvalidOperationException("quota");
                Json = json; Revision = revision;
            }
        }

        static readonly DateTime Fixed = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        MemoryStore _store;
        LocalServerClient _client;

        [SetUp]
        public void SetUp()
        {
            _store = new MemoryStore();
            _client = new LocalServerClient(_store, () => Fixed);
        }

        static string SaveJson(int currentMax = 100) =>
            JsonUtility.ToJson(new SaveData { healthTrueMax = 100, healthCurrentMax = currentMax });

        [Test]
        public void LocalClient_IsAlwaysLoggedInAsLocal()
        {
            Assert.AreEqual("local", _client.Username);
            Assert.IsTrue(_client.IsSignedIn);
            Assert.AreEqual("local", _client.PlayerId);
        }

        [Test]
        public void NewThenSaveThenLoad_RoundTripsJsonAndRevision()
        {
            var first = _client.LoadProfileAsync().Result;
            Assert.AreEqual(200, first.Status);
            Assert.IsTrue(first.IsNew);
            Assert.IsNull(first.Json);
            Assert.AreEqual(0, first.Revision);
            Assert.IsTrue(DateTime.TryParse(first.ServerTimeUtc, out _));

            var json = SaveJson(70);
            var saved = _client.SaveProfileAsync(json, 0).Result;
            Assert.AreEqual(200, saved.Status);
            Assert.AreEqual(json, saved.Json);
            Assert.AreEqual(1, saved.Revision);

            var loaded = _client.LoadProfileAsync().Result;
            Assert.IsFalse(loaded.IsNew);
            Assert.AreEqual(json, loaded.Json);
            Assert.AreEqual(1, loaded.Revision);
        }

        [Test]
        public void Save_NeverConflicts_WhateverBaseRevision()
        {
            foreach (var baseRev in new[] { 0, 7, -3, 99 })
            {
                var r = _client.SaveProfileAsync(SaveJson(), baseRev).Result;
                Assert.AreEqual(200, r.Status);
                Assert.IsFalse(r.Conflict);
            }
            Assert.AreEqual(4, _store.Revision);
        }

        [Test]
        public void Save_WriteThrows_StillReturns200()
        {
            _store.ThrowOnWrite = true;
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Save failed"));
            Assert.AreEqual(200, _client.SaveProfileAsync(SaveJson(), 0).Result.Status);
        }

        [Test]
        public void Pending_IsOkWithNoFight_CommitIs400_AckTrue_SendOk()
        {
            var pending = _client.GetPendingFightAsync().Result;
            Assert.IsTrue(pending.Ok);
            Assert.IsFalse(pending.HasPending);

            var commit = _client.CommitFightAsync("f", "e", false).Result;
            Assert.AreEqual(400, commit.Status);
            Assert.IsNotEmpty(commit.Error);

            Assert.IsTrue(_client.AcknowledgeFightAsync("f").Result);
            var send = _client.SendAsync("GET", "/x").Result;
            Assert.IsTrue(send.Ok);
            Assert.AreEqual("", send.Body);
        }

        [Test]
        public void CorruptStoredJson_LoadsAsNew()
        {
            _store.Json = "not json {{{";
            _store.Revision = 5;
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable"));
            var r = _client.LoadProfileAsync().Result;
            Assert.AreEqual(200, r.Status);
            Assert.IsTrue(r.IsNew);
            Assert.IsNull(r.Json);
        }

        [Test]
        public void ProfileSync_LoadAndSave_NeverRaisesConnectionLost()
        {
            double now = 0;
            int lost = 0;
            var sync = new ProfileSync(_client, () => SaveJson(), () => now, 1.0);
            sync.ConnectionLost += () => lost++;
            Assert.AreEqual(ProfileLoadOutcome.New, sync.LoadAsync().Result);
            sync.RequestSave();
            sync.Flush();
            sync.RequestSave();
            now = 5;
            sync.Flush();
            Assert.AreEqual(0, lost);
            Assert.AreEqual(2, _store.Revision);
            Assert.AreEqual(ProfileLoadOutcome.Existing, sync.LoadAsync().Result);
        }

        [Test]
        public void FeedFight_ThroughServerFightService_Returns400_NoConnectionLost()
        {
            int revisions = 0;
            var svc = new ServerFightService(_client, () => false, r => revisions++);
            var attempt = svc.Begin("enc", 100, 50, 0, 0);
            var response = svc.CommitAsync(attempt).Result;
            Assert.AreEqual(400, response.Status);
            Assert.AreEqual(0, revisions);
        }

        [Test]
        public void TimeAway_RegenCreditedByPlayerHealth()
        {
            // Saved at 40/100, last regen tick at Fixed; reloaded 3 intervals (30s each) later.
            var save = JsonUtility.FromJson<SaveData>(SaveJson(40));
            save.healthLastRegenUtcTicks = Fixed.Ticks;
            _store.Json = JsonUtility.ToJson(save);
            _store.Revision = 1;

            var later = Fixed.AddSeconds(95);
            var client = new LocalServerClient(_store, () => later);
            var loaded = client.LoadProfileAsync().Result;
            var data = JsonUtility.FromJson<SaveData>(loaded.Json);

            var health = new PlayerHealth(100, 10, 30f, () => later);
            health.LoadState(data.healthTrueMax, data.healthCurrentMax, data.healthLastRegenUtcTicks);
            health.SetServerTime(DateTime.Parse(loaded.ServerTimeUtc, null,
                System.Globalization.DateTimeStyles.RoundtripKind));
            health.Regenerate();
            Assert.AreEqual(70, health.CurrentMaxHealth);
        }

        class ThrowingReadStore : ILocalProfileStore
        {
            public string Json => throw new InvalidOperationException("storage unavailable");
            public int Revision => 0;
            public void Write(string json, int revision) { }
        }

        [Test]
        public void DebouncedBurst_ThroughProfileSync_StoresLastJson_NoConnectionLost()
        {
            double now = 0;
            int version = 100;
            int lost = 0;
            var sync = new ProfileSync(_client, () => SaveJson(version), () => now, 1.0);
            sync.ConnectionLost += () => lost++;
            Assert.AreEqual(ProfileLoadOutcome.New, sync.LoadAsync().Result);

            // Five changes within the debounce window (0.5s total): nothing is sent yet.
            for (int i = 1; i <= 5; i++)
            {
                version = 100 - i;
                sync.RequestSave();
                now += 0.1;
                sync.Pump();
            }
            Assert.AreEqual(0, sync.SaveCount);
            Assert.IsTrue(sync.HasPendingSave);

            sync.Flush();
            Assert.AreEqual(1, sync.SaveCount);
            Assert.AreEqual(SaveJson(95), _store.Json);
            Assert.AreEqual(1, _store.Revision);
            Assert.IsFalse(sync.HasPendingSave);
            Assert.AreEqual(0, lost);
        }

        [Test]
        public void SaveAfter400FightFallback_StillSucceeds_NoConnectionLost()
        {
            double now = 0;
            int lost = 0;
            int revisions = 0;
            var sync = new ProfileSync(_client, () => SaveJson(80), () => now, 1.0);
            sync.ConnectionLost += () => lost++;
            Assert.AreEqual(ProfileLoadOutcome.New, sync.LoadAsync().Result);

            var fights = new ServerFightService(_client, () => false, r => revisions++);
            var attempt = fights.Begin("enc", 100, 50, 0, 0);
            Assert.AreEqual(400, fights.CommitAsync(attempt).Result.Status);
            Assert.AreEqual(0, revisions);

            sync.RequestSave();
            sync.Flush();
            Assert.AreEqual(0, lost);
            Assert.AreEqual(SaveJson(80), _store.Json);
            Assert.AreEqual(1, _store.Revision);
            Assert.IsFalse(sync.HasPendingSave);
        }

        [Test]
        public void PageReload_FreshClientOverSameStore_LoadsLastSavedJsonAsExisting()
        {
            var json = SaveJson(60);
            Assert.AreEqual(1, _client.SaveProfileAsync(json, 0).Result.Revision);

            var reloadClient = new LocalServerClient(_store, () => Fixed.AddMinutes(10));
            var loaded = reloadClient.LoadProfileAsync().Result;
            Assert.AreEqual(200, loaded.Status);
            Assert.IsFalse(loaded.IsNew);
            Assert.AreEqual(json, loaded.Json);
            Assert.AreEqual(1, loaded.Revision);

            int lost = 0;
            var sync = new ProfileSync(reloadClient, () => json, () => 0, 1.0);
            sync.ConnectionLost += () => lost++;
            Assert.AreEqual(ProfileLoadOutcome.Existing, sync.LoadAsync().Result);
            Assert.AreEqual(0, lost);
        }

        [Test]
        public void StorageWriteThrows_ProfileSyncSave_StillOk_NoConnectionLost()
        {
            _store.ThrowOnWrite = true;
            double now = 0;
            int lost = 0;
            var sync = new ProfileSync(_client, () => SaveJson(90), () => now, 1.0);
            sync.ConnectionLost += () => lost++;
            Assert.AreEqual(ProfileLoadOutcome.New, sync.LoadAsync().Result);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Save failed"));
            sync.RequestSave();
            sync.Flush();
            Assert.AreEqual(1, sync.SaveCount);
            Assert.AreEqual(0, lost);
            Assert.IsFalse(sync.HasPendingSave);
        }

        [Test]
        public void StorageReadThrows_LoadsAsNew_Ok()
        {
            var client = new LocalServerClient(new ThrowingReadStore(), () => Fixed);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Read failed"));
            var r = client.LoadProfileAsync().Result;
            Assert.AreEqual(200, r.Status);
            Assert.IsTrue(r.IsNew);
            Assert.IsNull(r.Json);
        }
    }
}
