using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ProtocolBridgeLogTests : BridgeTestBase
    {
        [Test]
        public void Log_LaunchAndRefresh_HasTypesButNoToken()
        {
            Begin("#host=chang&v=1");
            Transport.Deliver(Message("launch", null, LaunchPayload("very-secret-token")));
            Bridge.RequestTokenAsync();
            Transport.Deliver(Message("auth.token", "g1", new JObject { ["token"] = "another-secret-token" }));
            var text = string.Join("\n", Logs);
            StringAssert.Contains("ready", text);
            StringAssert.Contains("launch", text);
            StringAssert.Contains("auth.refresh id=g1", text);
            StringAssert.Contains("auth.token id=g1", text);
            StringAssert.DoesNotContain("very-secret-token", text);
            StringAssert.DoesNotContain("another-secret-token", text);
        }

        [Test]
        public void Log_ErrorReply_HasNoPayload()
        {
            BeginHosted();
            Bridge.RequestTokenAsync();
            Transport.Deliver(Message("error", null, new JObject { ["code"] = "denied", ["message"] = "secret-detail", ["replyTo"] = "g1" }));
            var text = string.Join("\n", Logs);
            StringAssert.Contains("error", text);
            StringAssert.DoesNotContain("secret-detail", text);
            StringAssert.DoesNotContain("denied", text);
        }
    }
}
