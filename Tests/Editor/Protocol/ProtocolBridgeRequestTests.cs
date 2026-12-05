using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ProtocolBridgeRequestTests : BridgeTestBase
    {
        private static JObject TokenPayload(string token)
        {
            return new JObject { ["token"] = token };
        }

        [Test]
        public void RequestToken_SendsAuthRefreshWithId()
        {
            BeginHosted();
            Bridge.RequestTokenAsync();
            var requests = Transport.SentEnvelopes("auth.refresh");
            Assert.AreEqual(1, requests.Count);
            Assert.AreEqual("g1", requests[0].Id);
        }

        [Test]
        public void RequestIds_AreUnique()
        {
            BeginHosted();
            Bridge.RequestTokenAsync();
            Bridge.RequestTokenAsync();
            var requests = Transport.SentEnvelopes("auth.refresh");
            Assert.AreNotEqual(requests[0].Id, requests[1].Id);
        }

        [Test]
        public void AuthToken_MatchingId_CompletesWithToken()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Transport.Deliver(Message("auth.token", "g1", TokenPayload("fresh")));
            Assert.AreEqual(TaskStatus.RanToCompletion, task.Status);
            Assert.AreEqual("fresh", task.Result);
        }

        [Test]
        public void AuthToken_UnknownId_Ignored()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Transport.Deliver(Message("auth.token", "g99", TokenPayload("fresh")));
            Assert.IsFalse(task.IsCompleted);
        }

        [Test]
        public void AuthToken_NoId_Ignored()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Transport.Deliver(Message("auth.token", null, TokenPayload("fresh")));
            Assert.IsFalse(task.IsCompleted);
        }

        [Test]
        public void TwoRequests_RepliesOutOfOrder_EachMatched()
        {
            BeginHosted();
            var first = Bridge.RequestTokenAsync();
            var second = Bridge.RequestTokenAsync();
            Transport.Deliver(Message("auth.token", "g2", TokenPayload("second")));
            Transport.Deliver(Message("auth.token", "g1", TokenPayload("first")));
            Assert.AreEqual("first", first.Result);
            Assert.AreEqual("second", second.Result);
        }

        [Test]
        public void Error_WithReplyTo_FailsRequestWithCodeAndMessage()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Transport.Deliver(Message("error", null, new JObject { ["code"] = "denied", ["message"] = "No.", ["replyTo"] = "g1" }));
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
            var exception = (HostBridgeException)task.Exception.InnerException;
            Assert.AreEqual("denied", exception.Code);
            Assert.AreEqual("No.", exception.Message);
        }

        [Test]
        public void WrongReplyType_FailsRequest()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Transport.Deliver(Message("purchase.result", "g1", new JObject { ["result"] = "success" }));
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
            Assert.AreEqual("protocol", ((HostBridgeException)task.Exception.InnerException).Code);
        }

        [Test]
        public void NoReplyIn10Seconds_FailsWithTimeout()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Bridge.Tick(9.9);
            Assert.IsFalse(task.IsCompleted);
            Bridge.Tick(10.0);
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
            Assert.AreEqual("timeout", ((HostBridgeException)task.Exception.InnerException).Code);
        }

        [Test]
        public void ReplyAfterTimeout_Ignored()
        {
            BeginHosted();
            var task = Bridge.RequestTokenAsync();
            Bridge.Tick(10.0);
            Transport.Deliver(Message("auth.token", "g1", TokenPayload("late")));
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
        }

        [Test]
        public void SynchronousReply_CompletesRequest()
        {
            BeginHosted();
            Transport.AutoReply = (transport, envelope, target) =>
            {
                if (envelope.Type == "auth.refresh")
                {
                    transport.Deliver(Message("auth.token", envelope.Id, TokenPayload("instant")));
                }
            };
            var task = Bridge.RequestTokenAsync();
            Assert.AreEqual("instant", task.Result);
        }

        [Test]
        public void RequestToken_Standalone_Fails()
        {
            Begin("");
            var task = Bridge.RequestTokenAsync();
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void RequestToken_Navigate_Fails()
        {
            Begin("#host=chang&v=1&token=abc&env=dev");
            var task = Bridge.RequestTokenAsync();
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
            Assert.AreEqual(0, Transport.Sent.Count);
        }
    }
}
