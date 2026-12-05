using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public abstract class BridgeTestBase
    {
        protected const string Dev = "https://dev.kruchaang.win";

        protected RecordingTransport Transport;
        protected ProtocolBridge Bridge;
        protected List<string> Logs;
        protected int ResolvedCount;

        protected void Begin(string hash, HostChannel channel = HostChannel.Window, string[] extraOrigins = null)
        {
            Transport = new RecordingTransport { Channel = channel };
            Logs = new List<string>();
            ResolvedCount = 0;
            Bridge = new ProtocolBridge(Transport, extraOrigins, Logs.Add);
            Bridge.Resolved += _ => ResolvedCount++;
            Bridge.Start(HostFragment.Parse(hash, extraOrigins), 0);
        }

        protected void BeginHosted(string token = "tok", string origin = Dev, HostChannel channel = HostChannel.Window)
        {
            Begin("#host=chang&v=1", channel);
            Transport.Deliver(Message("launch", null, LaunchPayload(token)), origin);
            Assert.IsTrue(Bridge.IsHosted);
            Transport.Sent.Clear();
        }

        protected static JObject LaunchPayload(string token = "tok")
        {
            return new JObject
            {
                ["token"] = token,
                ["env"] = "dev",
                ["apiUrl"] = "https://dev-api.kruchaang.win",
                ["contentUrl"] = "https://content.kruchaang.win/dev/"
            };
        }

        protected static string Message(string type, string id = null, JObject payload = null, int version = 1)
        {
            var root = new JObject { ["v"] = version, ["type"] = type };
            if (id != null)
            {
                root["id"] = id;
            }

            root["payload"] = payload ?? new JObject();
            return root.ToString(Newtonsoft.Json.Formatting.None);
        }
    }
}
