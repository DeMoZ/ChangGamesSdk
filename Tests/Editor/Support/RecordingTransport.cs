using System;
using System.Collections.Generic;

namespace KruChaang.Games.Tests
{
    public sealed class RecordingTransport : IHostTransport
    {
        public HostChannel Channel { get; set; } = HostChannel.Window;
        public string Hostname { get; set; }
        public List<KeyValuePair<string, string>> Sent { get; } = new List<KeyValuePair<string, string>>();
        public List<string> Navigations { get; } = new List<string>();
        public Action<RecordingTransport, Envelope, string> AutoReply { get; set; }

        public event Action<InboundMessage> Received;

        public void Send(string json, string targetOrigin)
        {
            Sent.Add(new KeyValuePair<string, string>(json, targetOrigin));
            if (AutoReply != null)
            {
                var envelope = ProtocolCodec.Parse(json);
                if (envelope != null)
                {
                    AutoReply(this, envelope, targetOrigin);
                }
            }
        }

        public void Navigate(string url)
        {
            Navigations.Add(url);
        }

        public void Deliver(string data, string origin = "https://dev.kruchaang.win", bool fromParent = true)
        {
            Received?.Invoke(new InboundMessage(data, origin, fromParent, Channel));
        }

        public void DeliverAs(HostChannel channel, string data, string origin = "https://dev.kruchaang.win", bool fromParent = true)
        {
            Received?.Invoke(new InboundMessage(data, origin, fromParent, channel));
        }

        public List<Envelope> SentEnvelopes(string type = null)
        {
            var result = new List<Envelope>();
            foreach (var entry in Sent)
            {
                var envelope = ProtocolCodec.Parse(entry.Key);
                if (envelope != null && (type == null || envelope.Type == type))
                {
                    result.Add(envelope);
                }
            }

            return result;
        }
    }
}
