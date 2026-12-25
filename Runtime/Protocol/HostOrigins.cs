using System;
using System.Collections.Generic;

namespace KruChaang.Games
{
    public static class HostOrigins
    {
        public static readonly IReadOnlyList<string> Default = new[]
        {
            "https://kruchaang.win",
            "https://www.kruchaang.win",
            "https://staging.kruchaang.win",
            "https://dev.kruchaang.win"
        };

        public static bool IsAllowed(string origin, IEnumerable<string> extraOrigins)
        {
            if (string.IsNullOrEmpty(origin))
            {
                return false;
            }

            for (var i = 0; i < Default.Count; i++)
            {
                if (string.Equals(Default[i], origin, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            if (extraOrigins != null)
            {
                foreach (var extra in extraOrigins)
                {
                    if (string.Equals(extra, origin, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
