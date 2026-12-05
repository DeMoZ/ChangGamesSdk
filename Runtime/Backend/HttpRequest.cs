using System.Collections.Generic;

namespace KruChaang.Games
{
    public sealed class HttpRequest
    {
        public string Method { get; set; }
        public string Url { get; set; }
        public Dictionary<string, string> Headers { get; } = new Dictionary<string, string>();
        public string Body { get; set; }
    }
}
