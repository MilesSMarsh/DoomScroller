using System.Threading.Tasks;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.UI;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class AccountScreenModelTests
    {
        private int _calls;
        private TaskCompletionSource<AuthResult> _pending;

        [SetUp]
        public void SetUp() { _calls = 0; }

        private AccountScreenModel Make(AuthResult result)
        {
            return new AccountScreenModel(
                (u, p) => { _calls++; return Task.FromResult(result); },
                (u, p) => { _calls++; return Task.FromResult(result); });
        }

        [Test]
        public void VisibleOnlyWhenLoginRequired()
        {
            var m = Make(new AuthResult(AuthError.None));
            Assert.IsFalse(m.Visible);
            m.OnAccountState(AccountState.Unknown);
            Assert.IsFalse(m.Visible, "no flash at startup");
            m.OnAccountState(AccountState.LoginRequired);
            Assert.IsTrue(m.Visible);
            m.OnAccountState(AccountState.LoggedIn);
            Assert.IsFalse(m.Visible);
        }

        [TestCase(AuthError.Taken)]
        [TestCase(AuthError.Invalid)]
        [TestCase(AuthError.WrongCredentials)]
        [TestCase(AuthError.RateLimited)]
        [TestCase(AuthError.Offline)]
        public void EachErrorShowsItsOwnMessage(AuthError error)
        {
            var m = Make(new AuthResult(error));
            m.OnAccountState(AccountState.LoginRequired);
            m.LoginAsync("bob", "pw").Wait();
            Assert.IsNotEmpty(m.Error);
            Assert.AreEqual(AccountScreenModel.MessageFor(error), m.Error);
            Assert.IsFalse(m.Busy);
            Assert.IsTrue(m.Visible);
        }

        [Test]
        public void ErrorMessagesAreDistinct()
        {
            var set = new System.Collections.Generic.HashSet<string>();
            foreach (var e in new[] { AuthError.Taken, AuthError.Invalid, AuthError.WrongCredentials, AuthError.RateLimited, AuthError.Offline })
            {
                Assert.IsTrue(set.Add(AccountScreenModel.MessageFor(e)));
            }
        }

        [Test]
        public void BusyWhileRequestInFlightAndSecondSubmitIgnored()
        {
            _pending = new TaskCompletionSource<AuthResult>();
            var m = new AccountScreenModel((u, p) => { _calls++; return _pending.Task; }, (u, p) => _pending.Task);
            m.OnAccountState(AccountState.LoginRequired);
            var first = m.RegisterAsync("bob", "pw");
            Assert.IsTrue(m.Busy);
            m.RegisterAsync("bob", "pw");
            Assert.AreEqual(1, _calls);
            _pending.SetResult(new AuthResult(AuthError.Taken));
            first.Wait();
            Assert.IsFalse(m.Busy);
        }

        [Test]
        public void EmptyFieldsShowMessageWithoutRequest()
        {
            var m = Make(new AuthResult(AuthError.None));
            m.OnAccountState(AccountState.LoginRequired);
            m.LoginAsync("  ", "pw").Wait();
            m.LoginAsync("bob", "").Wait();
            Assert.AreEqual(0, _calls);
            Assert.AreEqual(AccountScreenModel.EmptyFieldsMessage, m.Error);
        }

        [Test]
        public void SuccessThenLoggedInHidesAndClearsError()
        {
            var m = Make(new AuthResult(AuthError.Taken));
            m.OnAccountState(AccountState.LoginRequired);
            m.RegisterAsync("bob", "pw").Wait();
            Assert.IsNotEmpty(m.Error);
            m.OnAccountState(AccountState.LoggedIn);
            Assert.IsFalse(m.Visible);
            Assert.AreEqual("", m.Error);
        }

        [Test]
        public void ThrownRequestBecomesOfflineMessage()
        {
            var m = new AccountScreenModel((u, p) => throw new System.Exception("x"), (u, p) => throw new System.Exception("x"));
            m.OnAccountState(AccountState.LoginRequired);
            m.LoginAsync("bob", "pw").Wait();
            Assert.AreEqual(AccountScreenModel.MessageFor(AuthError.Offline), m.Error);
            Assert.IsFalse(m.Busy);
        }

        [Test]
        public void LogoutConfirmRouting()
        {
            var called = 0;
            var m = new LogoutConfirmModel(() => { called++; return Task.FromResult(true); });
            Assert.IsFalse(m.ConfirmVisible);
            m.ConfirmAsync().Wait();
            Assert.AreEqual(0, called, "no logout without a confirm prompt");
            m.Request();
            Assert.IsTrue(m.ConfirmVisible);
            m.Cancel();
            Assert.IsFalse(m.ConfirmVisible);
            Assert.AreEqual(0, called);
            m.Request();
            Assert.IsTrue(m.ConfirmAsync().Result);
            Assert.AreEqual(1, called);
            Assert.IsFalse(m.ConfirmVisible);
            Assert.AreEqual("", m.Error);
        }

        [Test]
        public void RefusedLogoutShowsMessage()
        {
            var m = new LogoutConfirmModel(() => Task.FromResult(false));
            m.Request();
            Assert.IsFalse(m.ConfirmAsync().Result);
            Assert.AreEqual(LogoutConfirmModel.RefusedText, m.Error);
            Assert.IsFalse(m.ConfirmVisible);
        }
    }
}
