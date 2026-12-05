using System.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ProtocolBridgeLaunchTests : BridgeTestBase
    {
        private const string BridgeHash = "#host=chang&v=1";

        [Test]
        public void Start_Standalone_ResolvesAtOnceAndSendsNothing()
        {
            Begin("");
            Assert.AreEqual(HostMode.Standalone, Bridge.Result.Mode);
            Assert.IsFalse(Bridge.IsHosted);
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void Start_Bridge_SendsReadyOncePerAllowedOrigin()
        {
            Begin(BridgeHash);
            Assert.AreEqual(4, Transport.Sent.Count);
            CollectionAssert.AreEquivalent(HostOrigins.Default, Transport.Sent.Select(entry => entry.Value).ToArray());
            Assert.IsTrue(Transport.Sent.All(entry => entry.Key == "{\"v\":1,\"type\":\"ready\",\"payload\":{\"protocol\":1}}"));
            Assert.IsNull(Bridge.Result);
        }

        [Test]
        public void Start_Bridge_NeverTargetsStar()
        {
            Begin(BridgeHash);
            Assert.IsFalse(Transport.Sent.Any(entry => entry.Value == "*" || entry.Value == null));
        }

        [Test]
        public void Start_BridgeWithExtraOrigin_AlsoTargetsIt()
        {
            Begin(BridgeHash, HostChannel.Window, new[] { "http://localhost:8001" });
            Assert.AreEqual(5, Transport.Sent.Count);
            Assert.IsTrue(Transport.Sent.Any(entry => entry.Value == "http://localhost:8001"));
        }

        [Test]
        public void Start_ChangHost_SendsReadyOnceWithoutOrigin()
        {
            Begin(BridgeHash, HostChannel.ChangHost);
            Assert.AreEqual(1, Transport.Sent.Count);
            Assert.IsNull(Transport.Sent[0].Value);
            Assert.AreEqual("ready", Transport.SentEnvelopes()[0].Type);
        }

        [Test]
        public void Launch_FromAllowedParent_ResolvesHosted()
        {
            Begin(BridgeHash);
            Transport.Deliver(Message("launch", null, LaunchPayload("abc")));
            Assert.IsTrue(Bridge.IsHosted);
            Assert.AreEqual(HostMode.Bridge, Bridge.Mode);
            Assert.AreEqual("abc", Bridge.Launch.Token);
            Assert.AreEqual(Dev, Bridge.HostOrigin);
        }

        [Test]
        public void Launch_FromForeignOrigin_Ignored()
        {
            Begin(BridgeHash);
            Transport.Deliver(Message("launch", null, LaunchPayload()), "https://evil.example");
            Assert.IsNull(Bridge.Result);
        }

        [Test]
        public void Launch_FromLookAlikeOrigin_Ignored()
        {
            Begin(BridgeHash);
            Transport.Deliver(Message("launch", null, LaunchPayload()), "https://kruchaang.win.evil.example");
            Transport.Deliver(Message("launch", null, LaunchPayload()), "http://kruchaang.win");
            Assert.IsNull(Bridge.Result);
        }

        [Test]
        public void Launch_NotFromParent_Ignored()
        {
            Begin(BridgeHash);
            Transport.Deliver(Message("launch", null, LaunchPayload()), Dev, false);
            Assert.IsNull(Bridge.Result);
        }

        [Test]
        public void Launch_InvalidPayload_IgnoredAndWaitContinues()
        {
            Begin(BridgeHash);
            var payload = LaunchPayload();
            payload["token"] = "";
            Transport.Deliver(Message("launch", null, payload));
            Assert.IsNull(Bridge.Result);
            Transport.Deliver(Message("launch", null, LaunchPayload()));
            Assert.IsTrue(Bridge.IsHosted);
        }

        [Test]
        public void NoLaunchIn5Seconds_ResolvesStandalone()
        {
            Begin(BridgeHash);
            Bridge.Tick(4.99);
            Assert.IsNull(Bridge.Result);
            Bridge.Tick(5.0);
            Assert.AreEqual(HostMode.Standalone, Bridge.Result.Mode);
        }

        [Test]
        public void LaunchAt4Point9Seconds_ResolvesHosted()
        {
            Begin(BridgeHash);
            Bridge.Tick(4.9);
            Transport.Deliver(Message("launch", null, LaunchPayload()));
            Bridge.Tick(6.0);
            Assert.IsTrue(Bridge.IsHosted);
        }

        [Test]
        public void LaunchAfterTimeout_Ignored()
        {
            Begin(BridgeHash);
            Bridge.Tick(5.0);
            Transport.Deliver(Message("launch", null, LaunchPayload()));
            Assert.IsFalse(Bridge.IsHosted);
            Assert.AreEqual(1, ResolvedCount);
        }

        [Test]
        public void SecondLaunch_Ignored()
        {
            Begin(BridgeHash);
            Transport.Deliver(Message("launch", null, LaunchPayload("first")));
            Transport.Deliver(Message("launch", null, LaunchPayload("second")));
            Assert.AreEqual("first", Bridge.Launch.Token);
        }

        [Test]
        public void AfterLaunch_OtherAllowedOrigin_Ignored()
        {
            BeginHosted();
            var paused = 0;
            Bridge.Paused += () => paused++;
            Transport.Deliver(Message("pause"), "https://kruchaang.win");
            Assert.AreEqual(0, paused);
        }

        [Test]
        public void AfterLaunch_SendsOnlyToLaunchOrigin()
        {
            BeginHosted(origin: "https://staging.kruchaang.win");
            Bridge.Exit("player");
            Assert.AreEqual(1, Transport.Sent.Count);
            Assert.AreEqual("https://staging.kruchaang.win", Transport.Sent[0].Value);
        }

        [Test]
        public void ChangHost_WindowMessage_Ignored()
        {
            Begin(BridgeHash, HostChannel.ChangHost);
            Transport.DeliverAs(HostChannel.Window, Message("launch", null, LaunchPayload()));
            Assert.IsNull(Bridge.Result);
        }

        [Test]
        public void ChangHost_Launch_Accepted()
        {
            Begin(BridgeHash, HostChannel.ChangHost);
            Transport.Deliver(Message("launch", null, LaunchPayload()), null, false);
            Assert.IsTrue(Bridge.IsHosted);
            Assert.IsNull(Bridge.HostOrigin);
        }

        [Test]
        public void Navigate_ResolvesHostedFromFragmentWithoutReady()
        {
            Begin("#host=chang&v=1&token=abc.def.ghi&env=dev");
            Assert.AreEqual(HostMode.Navigate, Bridge.Result.Mode);
            Assert.AreEqual("abc.def.ghi", Bridge.Launch.Token);
            Assert.AreEqual("https://dev-api.kruchaang.win", Bridge.Launch.ApiUrl);
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void Resolved_RaisedExactlyOnce()
        {
            Begin(BridgeHash);
            Transport.Deliver(Message("launch", null, LaunchPayload()));
            Transport.Deliver(Message("launch", null, LaunchPayload()));
            Bridge.Tick(10);
            Assert.AreEqual(1, ResolvedCount);
        }
    }
}
