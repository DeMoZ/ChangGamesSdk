using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class FakesEndToEndTests
    {
        [Test]
        public void HostedSession_ReadsSavesAndBuysThroughFakes()
        {
            var backend = new FakeBackend();
            var host = new FakeHost { Backend = backend };
            host.PurchaseResults["mytharmy.full"] = PurchaseResult.Success;

            var bridge = new ProtocolBridge(host);
            bridge.Start(HostFragment.Parse("#host=chang&v=1", null), 0.0);
            host.Flush();

            var session = PlayerSession.CreateAsync(bridge, bridge.Result, new PlayerSessionOptions
            {
                GameId = "mytharmy",
                HttpTransport = backend,
                Delay = new ImmediateDelay()
            }).Result;

            var me = session.Backend.GetMeAsync().Result;
            Assert.AreEqual("fake-player-1", me.PlayerId);

            var save = session.Backend.PutSaveAsync("mytharmy", 0, "{\"wave\":5}").Result;
            Assert.AreEqual(SaveStatus.Saved, save.Status);
            Assert.AreEqual(1, save.Revision);

            var purchaseTask = session.PurchaseAsync("mytharmy.full");
            host.Flush();
            var outcome = purchaseTask.Result;

            Assert.AreEqual(PurchaseResult.Success, outcome.Result);
            Assert.IsTrue(outcome.IsOwned);
        }
    }
}
