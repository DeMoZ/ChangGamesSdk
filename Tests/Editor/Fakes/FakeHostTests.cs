using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class FakeHostTests
    {
        private static (FakeHost host, ProtocolBridge bridge) CreateStartedBridge(bool silent = false)
        {
            var host = new FakeHost { Silent = silent };
            var bridge = new ProtocolBridge(host);
            bridge.Start(HostFragment.Parse("#host=chang&v=1", null), 0.0);
            return (host, bridge);
        }

        [Test]
        public void Ready_RepliesConfiguredLaunchOnFlush()
        {
            var (host, bridge) = CreateStartedBridge();
            host.Flush();

            Assert.IsTrue(bridge.IsHosted);
            Assert.AreEqual(HostMode.Bridge, bridge.Mode);
            Assert.AreEqual(host.Launch.Token, bridge.Launch.Token);
            Assert.AreEqual(host.Launch.Environment, bridge.Launch.Environment);
        }

        [Test]
        public void Ready_RoundTripsSafeAreaAndMuted()
        {
            var safeArea = new SafeArea { Top = 12f, Right = 4f, Bottom = 20f, Left = 8f };
            var host = new FakeHost
            {
                Launch = FakeHost.BuildLaunchInfo("tok", GameEnvironment.Dev, false, "en", "th", safeArea, muted: true)
            };
            var bridge = new ProtocolBridge(host);
            bridge.Start(HostFragment.Parse("#host=chang&v=1", null), 0.0);
            host.Flush();

            Assert.IsTrue(bridge.IsHosted);
            Assert.AreEqual(12f, bridge.Launch.SafeArea.Top);
            Assert.AreEqual(4f, bridge.Launch.SafeArea.Right);
            Assert.AreEqual(20f, bridge.Launch.SafeArea.Bottom);
            Assert.AreEqual(8f, bridge.Launch.SafeArea.Left);
            Assert.IsTrue(bridge.Launch.Muted);
        }

        [Test]
        public void NoFlush_NothingDelivered()
        {
            var (_, bridge) = CreateStartedBridge();

            Assert.IsNull(bridge.Result);
            Assert.IsFalse(bridge.IsHosted);
        }

        [Test]
        public void Silent_BridgeStandaloneAfter5Seconds()
        {
            var (host, bridge) = CreateStartedBridge(silent: true);
            host.Flush();

            bridge.Tick(4.9);
            Assert.IsNull(bridge.Result);

            bridge.Tick(5.0);
            Assert.IsNotNull(bridge.Result);
            Assert.IsFalse(bridge.IsHosted);
            Assert.AreEqual(HostMode.Standalone, bridge.Mode);
        }

        [Test]
        public void AuthRefresh_RepliesNextToken()
        {
            var (host, bridge) = CreateStartedBridge();
            host.NextToken = "fresh-tok";
            host.Flush();

            var task = bridge.RequestTokenAsync();
            Assert.IsFalse(task.IsCompleted);

            host.Flush();
            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("fresh-tok", task.Result);
        }

        [Test]
        public void Purchase_RepliesConfiguredResult()
        {
            var (host, bridge) = CreateStartedBridge();
            host.PurchaseResults["mytharmy.full"] = PurchaseResult.SignInNeeded;
            host.Flush();

            var task = bridge.RequestPurchaseAsync("mytharmy.full");
            host.Flush();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(PurchaseResult.SignInNeeded, task.Result);
            CollectionAssert.AreEqual(new[] { "mytharmy.full" }, host.PurchaseRequests);
        }

        [Test]
        public void Purchase_SuccessGrantsInFakeBackend()
        {
            var backend = new FakeBackend();
            var (host, bridge) = CreateStartedBridge();
            host.Backend = backend;
            host.PurchaseResults["mytharmy.full"] = PurchaseResult.Success;
            host.Flush();

            var task = bridge.RequestPurchaseAsync("mytharmy.full");
            host.Flush();

            Assert.AreEqual(PurchaseResult.Success, task.Result);
            var client = new BackendClient(host.Launch.ApiUrl, backend, new HostTokenSource(bridge), null, new ImmediateDelay());
            var owned = client.GetEntitlementsAsync().Result;
            CollectionAssert.Contains(owned, "mytharmy.full");
        }

        [Test]
        public void PauseResume_ReachBridge()
        {
            var (host, bridge) = CreateStartedBridge();
            host.Flush();
            var paused = 0;
            var resumed = 0;
            bridge.Paused += () => paused++;
            bridge.Resumed += () => resumed++;

            host.Pause();
            host.Resume();
            host.Flush();

            Assert.AreEqual(1, paused);
            Assert.AreEqual(1, resumed);
        }

        [Test]
        public void Back_ReachesBridge()
        {
            var (host, bridge) = CreateStartedBridge();
            host.Flush();
            var back = 0;
            bridge.BackRequested += () => back++;

            host.Back();
            host.Flush();

            Assert.AreEqual(1, back);
        }

        [Test]
        public void RecordsExitReason()
        {
            var (host, bridge) = CreateStartedBridge();
            host.Flush();

            bridge.Exit("player");

            CollectionAssert.AreEqual(new[] { "player" }, host.Exits);
        }

        [Test]
        public void RecordsSignInRequest()
        {
            var (host, bridge) = CreateStartedBridge();
            host.Flush();

            bridge.RequestSignIn();

            Assert.AreEqual(1, host.SignInRequests);
        }

        [Test]
        public void RecordsReceivedTypes()
        {
            var (host, bridge) = CreateStartedBridge();
            host.Flush();
            bridge.RequestSignIn();
            bridge.Exit("done");

            CollectionAssert.AreEqual(new[] { MessageTypes.Ready, MessageTypes.SignInRequest, MessageTypes.Exit }, host.ReceivedTypes);
        }
    }
}
