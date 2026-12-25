using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public sealed class Envelope
    {
        public int Version { get; set; }
        public string Type { get; set; }
        public string Id { get; set; }
        public JObject Payload { get; set; } = new JObject();
    }
}
