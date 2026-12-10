using System;
using DoomScroller.Inventory;
using DoomScroller.Network;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    // Task 041 (QA): the offline build never reaches the account screen. ProfileSync over
    // LocalServerClient must load without raising LoginRequired, whatever the local store holds.
    public class AccountQaTests
    {
        class FakeLocalStore : ILocalProfileStore
        {
            public string Json { get; set; }
            public int Revision { get; set; }
            public void Write(string json, int revision) { Json = json; Revision = revision; }
        }

        int _login, _lost;

        ProfileSync MakeOfflineSync(ILocalProfileStore store)
        {
            var s = new ProfileSync(new LocalServerClient(store, () => new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc)),
                () => "{}", () => 0.0, 1.0);
            s.LoginRequired += () => _login++;
            s.ConnectionLost += () => _lost++;
            return s;
        }

        [SetUp]
        public void SetUp() { _login = 0; _lost = 0; }

        [Test]
        public void Offline_EmptyStore_LoadsAsNew_NeverLoginRequired()
        {
            var outcome = MakeOfflineSync(new FakeLocalStore()).LoadAsync().Result;
            Assert.AreEqual(ProfileLoadOutcome.New, outcome);
            Assert.AreEqual(0, _login);
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void Offline_StoredProfile_LoadsAsExisting_NeverLoginRequired()
        {
            var store = new FakeLocalStore { Json = "{\"gold\":42}", Revision = 3 };
            var outcome = MakeOfflineSync(store).LoadAsync().Result;
            Assert.AreEqual(ProfileLoadOutcome.Existing, outcome);
            Assert.AreEqual(0, _login);
        }

        [Test]
        public void Offline_UnreadableStoredProfile_StartsNew_NeverLoginRequired()
        {
            var store = new FakeLocalStore { Json = "not json at all {{{", Revision = 1 };
            var outcome = MakeOfflineSync(store).LoadAsync().Result;
            Assert.AreNotEqual(ProfileLoadOutcome.LoginRequired, outcome);
            Assert.AreEqual(0, _login);
        }

        [Test]
        public void Offline_Client_IsSignedIn_SoScreenStaysHidden()
        {
            IServerClient c = new LocalServerClient(new FakeLocalStore());
            Assert.IsTrue(c.IsSignedIn);
            Assert.AreEqual(0, _login);
        }
    }
}
