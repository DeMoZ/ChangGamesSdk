using System.Collections.Generic;

namespace KruChaang.Games
{
    public sealed class HostBridgeOptions
    {
        public IList<string> ExtraHostOrigins { get; set; } = new List<string>();
        public IHostTransport Transport { get; set; }
        public string Fragment { get; set; }
        public bool LogTraffic { get; set; }
    }
}
