using System;
using System.Collections.Generic;

namespace KruChaang.Games
{
    public sealed class HttpResponse
    {
        public int Status { get; set; }
        public Dictionary<string, string> Headers { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string Body { get; set; }
    }
}
