using System.Threading.Tasks;
using DoomScroller.UI;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class ConnectionLostModelTests
    {
        [Test]
        public void StartsHidden_LostShows()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => true);
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
            m.OnConnectionLost();
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void Retry_Success_Hides_AndPassesThroughConnecting()
        {
            var seen = new System.Collections.Generic.List<ConnectionLostState>();
            ConnectionLostModel m = null;
            m = new ConnectionLostModel(() => { seen.Add(m.State); return Task.CompletedTask; }, () => true);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            CollectionAssert.AreEqual(new[] { ConnectionLostState.Connecting }, seen);
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
        }

        [Test]
        public void Retry_Failure_ReturnsToLost()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => false);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void Retry_Throwing_ReturnsToLost_AndIgnoredWhenHidden()
        {
            var calls = 0;
            var m = new ConnectionLostModel(() => { calls++; throw new System.Exception("x"); }, () => false);
            m.RetryAsync().Wait();
            Assert.AreEqual(0, calls);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(1, calls);
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }
    }
}
