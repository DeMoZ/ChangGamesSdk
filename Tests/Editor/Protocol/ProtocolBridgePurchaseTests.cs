using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ProtocolBridgePurchaseTests
    {
        private static (ProtocolBridge bridge, RecordingTransport transport) CreateHostedBridge()
        {
            var transport = new RecordingTransport { Channel = HostChannel.Window };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse("#host=chang&v=1", null), 0.0);
            var launch = ProtocolCodec.Serialize(MessageTypes.Launch, null, new JObject
            {
                ["token"] = "tok",
                ["env"] = "dev",
                ["apiUrl"] = "https://dev-api.kruchaang.win",
                ["contentUrl"] = "https://content.kruchaang.win/dev/"
            });
            transport.Deliver(launch, "https://dev.kruchaang.win", true);
            transport.Sent.Clear();
            return (bridge, transport);
        }

        [Test]
        public void Purchase_SendsRequestWithProductIdAndId()
        {
            var (bridge, transport) = CreateHostedBridge();

            bridge.RequestPurchaseAsync("mytharmy.full");

            Assert.AreEqual(1, transport.Sent.Count);
            var env = ProtocolCodec.Parse(transport.Sent[0].Key);
            Assert.AreEqual(MessageTypes.PurchaseRequest, env.Type);
            Assert.IsNotEmpty(env.Id);
            Assert.AreEqual("mytharmy.full", (string)env.Payload["productId"]);
        }

        [TestCase("success", PurchaseResult.Success)]
        [TestCase("cancelled", PurchaseResult.Cancelled)]
        [TestCase("failed", PurchaseResult.Failed)]
        [TestCase("not-available", PurchaseResult.NotAvailable)]
        [TestCase("signin-needed", PurchaseResult.SignInNeeded)]
        public void PurchaseResult_Values_Map(string wire, PurchaseResult expected)
        {
            var (bridge, transport) = CreateHostedBridge();

            var task = bridge.RequestPurchaseAsync("mytharmy.full");
            var req = ProtocolCodec.Parse(transport.Sent[0].Key);
            var reply = ProtocolCodec.Serialize(MessageTypes.PurchaseResult, req.Id, new JObject { ["result"] = wire });
            transport.Deliver(reply, "https://dev.kruchaang.win", true);

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(expected, task.Result);
        }

        [Test]
        public void PurchaseResult_Unknown_IsFailed()
        {
            var (bridge, transport) = CreateHostedBridge();

            var task = bridge.RequestPurchaseAsync("mytharmy.full");
            var req = ProtocolCodec.Parse(transport.Sent[0].Key);
            var reply = ProtocolCodec.Serialize(MessageTypes.PurchaseResult, req.Id, new JObject { ["result"] = "weird-status" });
            transport.Deliver(reply, "https://dev.kruchaang.win", true);

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(PurchaseResult.Failed, task.Result);
        }

        [Test]
        public void Purchase_NoReplyIn300Seconds_IsFailed()
        {
            var (bridge, _) = CreateHostedBridge();

            var task = bridge.RequestPurchaseAsync("mytharmy.full");
            bridge.Tick(299.9);
            Assert.IsFalse(task.IsCompleted);

            bridge.Tick(300.0);
            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(PurchaseResult.Failed, task.Result);
        }

        [Test]
        public void Purchase_ErrorReply_IsFailed()
        {
            var (bridge, transport) = CreateHostedBridge();

            var task = bridge.RequestPurchaseAsync("mytharmy.full");
            var req = ProtocolCodec.Parse(transport.Sent[0].Key);
            var reply = ProtocolCodec.Serialize(MessageTypes.Error, null, new JObject
            {
                ["code"] = "store-error",
                ["message"] = "Billing unavailable",
                ["replyTo"] = req.Id
            });
            transport.Deliver(reply, "https://dev.kruchaang.win", true);

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(PurchaseResult.Failed, task.Result);
        }

        [Test]
        public void Purchase_Standalone_NotAvailableNothingSent()
        {
            var transport = new RecordingTransport { Channel = HostChannel.None };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse(null, null), 0.0);

            var task = bridge.RequestPurchaseAsync("mytharmy.full");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(PurchaseResult.NotAvailable, task.Result);
            Assert.AreEqual(0, transport.Sent.Count);
        }

        [Test]
        public void Purchase_Navigate_NotAvailable()
        {
            var transport = new RecordingTransport { Channel = HostChannel.None };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse("#host=chang&v=1&token=tok&env=dev", null), 0.0);

            var task = bridge.RequestPurchaseAsync("mytharmy.full");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(PurchaseResult.NotAvailable, task.Result);
            Assert.AreEqual(0, transport.Sent.Count);
        }

        [Test]
        public void SignIn_Hosted_SendsSigninRequest()
        {
            var (bridge, transport) = CreateHostedBridge();

            var sent = bridge.RequestSignIn();

            Assert.IsTrue(sent);
            Assert.AreEqual(1, transport.Sent.Count);
            var env = ProtocolCodec.Parse(transport.Sent[0].Key);
            Assert.AreEqual(MessageTypes.SignInRequest, env.Type);
            Assert.IsNull(env.Id);
        }

        [Test]
        public void SignIn_Standalone_ReturnsFalseNothingSent()
        {
            var transport = new RecordingTransport { Channel = HostChannel.None };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse(null, null), 0.0);

            var sent = bridge.RequestSignIn();

            Assert.IsFalse(sent);
            Assert.AreEqual(0, transport.Sent.Count);
        }
    }
}
