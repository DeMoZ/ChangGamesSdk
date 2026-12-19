using KruChaang.Games.Testing;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class PlayerSessionPurchaseTests
    {
        private const long NowUnix = 1760000000L;

        private static (PlayerSession session, ScriptedHttpTransport http, RecordingTransport transport) CreateHosted(string purchaseWireResult)
        {
            var transport = new RecordingTransport { Channel = HostChannel.Window };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse("#host=chang&v=1", null), 0.0);
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var launch = ProtocolCodec.Serialize(MessageTypes.Launch, null, new JObject
            {
                ["token"] = token,
                ["env"] = "dev",
                ["apiUrl"] = "https://dev-api.kruchaang.win",
                ["contentUrl"] = "https://content.kruchaang.win/dev/"
            });
            transport.Deliver(launch, "https://dev.kruchaang.win", true);
            transport.Sent.Clear();
            transport.AutoReply = (t, env, origin) =>
            {
                if (env != null && env.Type == MessageTypes.PurchaseRequest)
                {
                    var reply = ProtocolCodec.Serialize(MessageTypes.PurchaseResult, env.Id, new JObject { ["result"] = purchaseWireResult });
                    t.Deliver(reply, origin, true);
                }
            };

            var http = new ScriptedHttpTransport();
            var session = PlayerSession.CreateAsync(bridge, bridge.Result, new PlayerSessionOptions
            {
                HttpTransport = http,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;
            return (session, http, transport);
        }

        [Test]
        public void Purchase_SuccessAndListed_Owned()
        {
            var (session, http, _) = CreateHosted("success");
            http.Enqueue(200, "{\"owned\":[\"mytharmy.full\"]}");

            var outcome = session.PurchaseAsync("mytharmy.full").Result;

            Assert.AreEqual(PurchaseResult.Success, outcome.Result);
            Assert.IsTrue(outcome.IsOwned);
            Assert.AreEqual(1, http.Requests.Count);
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me/entitlements", http.Requests[0].Url);
        }

        [Test]
        public void Purchase_SuccessNotListed_NotOwned()
        {
            var (session, http, _) = CreateHosted("success");
            http.Enqueue(200, "{\"owned\":[]}");

            var outcome = session.PurchaseAsync("mytharmy.full").Result;

            Assert.AreEqual(PurchaseResult.Success, outcome.Result);
            Assert.IsFalse(outcome.IsOwned);
            Assert.AreEqual(1, http.Requests.Count);
        }

        [Test]
        public void Purchase_Cancelled_NoEntitlementsRead()
        {
            var (session, http, _) = CreateHosted("cancelled");

            var outcome = session.PurchaseAsync("mytharmy.full").Result;

            Assert.AreEqual(PurchaseResult.Cancelled, outcome.Result);
            Assert.IsFalse(outcome.IsOwned);
            Assert.AreEqual(0, http.Requests.Count);
        }

        [Test]
        public void Purchase_Standalone_NotAvailable()
        {
            var transport = new RecordingTransport { Channel = HostChannel.None };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse(null, null), 0.0);
            var http = new ScriptedHttpTransport();
            var session = PlayerSession.CreateAsync(bridge, bridge.Result, new PlayerSessionOptions
            {
                HttpTransport = http,
                StandaloneAuth = new FakeStandaloneAuth(),
                Delay = new ImmediateDelay()
            }).Result;

            var outcome = session.PurchaseAsync("mytharmy.full").Result;

            Assert.AreEqual(PurchaseResult.NotAvailable, outcome.Result);
            Assert.IsFalse(outcome.IsOwned);
            Assert.AreEqual(0, http.Requests.Count);
        }
    }
}
