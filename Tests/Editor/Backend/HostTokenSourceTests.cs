using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class HostTokenSourceTests : BridgeTestBase
    {
        [Test]
        public void GetToken_ReturnsLaunchToken()
        {
            BeginHosted("launch-token");
            var source = new HostTokenSource(Bridge);
            var task = source.GetTokenAsync(false);
            Assert.IsTrue(task.IsCompleted);
            Assert.AreEqual("launch-token", task.Result);
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void GetToken_ForceRefresh_UsesAuthToken()
        {
            BeginHosted("launch-token");
            Transport.AutoReply = (transport, envelope, target) =>
            {
                if (envelope.Type == "auth.refresh")
                {
                    transport.Deliver(Message("auth.token", envelope.Id, new JObject { ["token"] = "fresh-token" }));
                }
            };
            var source = new HostTokenSource(Bridge);
            var task = source.GetTokenAsync(true);
            Assert.AreEqual("fresh-token", task.Result);
            Assert.AreEqual("fresh-token", source.GetTokenAsync(false).Result);
        }
    }
}
