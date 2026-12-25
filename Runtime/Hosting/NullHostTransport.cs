using System;

namespace KruChaang.Games
{
    public sealed class NullHostTransport : IHostTransport
    {
        public HostChannel Channel => HostChannel.None;
        public string Hostname => null;

        public event Action<InboundMessage> Received
        {
            add { }
            remove { }
        }

        public void Send(string json, string targetOrigin)
        {
        }

        public void Navigate(string url)
        {
        }
    }
}
