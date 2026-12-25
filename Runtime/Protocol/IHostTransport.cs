using System;

namespace KruChaang.Games
{
    public interface IHostTransport
    {
        HostChannel Channel { get; }
        string Hostname { get; }
        event Action<InboundMessage> Received;
        void Send(string json, string targetOrigin);
        void Navigate(string url);
    }
}
