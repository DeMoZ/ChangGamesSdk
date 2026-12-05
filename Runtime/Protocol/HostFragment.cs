using System;
using System.Collections.Generic;

namespace KruChaang.Games
{
    public sealed class HostFragment
    {
        public HostMode Mode { get; private set; }
        public string Token { get; private set; }
        public GameEnvironment? Environment { get; private set; }
        public string ReturnUrl { get; private set; }
        public bool HasToken { get; private set; }

        public string ExitUrl
        {
            get
            {
                if (!string.IsNullOrEmpty(ReturnUrl))
                {
                    return ReturnUrl;
                }

                return $"{EnvironmentTable.ChangUrl(Environment ?? GameEnvironment.Production)}#games";
            }
        }

        public static HostFragment Parse(string hash, IEnumerable<string> extraOrigins)
        {
            var result = new HostFragment { Mode = HostMode.Standalone };
            if (string.IsNullOrEmpty(hash))
            {
                return result;
            }

            var text = hash[0] == '#' ? hash.Substring(1) : hash;
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var part in text.Split('&'))
            {
                if (part.Length == 0)
                {
                    continue;
                }

                var index = part.IndexOf('=');
                var key = index < 0 ? part : part.Substring(0, index);
                var value = index < 0 ? string.Empty : part.Substring(index + 1);
                values[Decode(key)] = Decode(value);
            }

            values.TryGetValue("token", out var token);
            result.HasToken = !string.IsNullOrEmpty(token);

            values.TryGetValue("host", out var host);
            values.TryGetValue("v", out var version);
            if (host != "chang" || version != "1")
            {
                return result;
            }

            if (!result.HasToken)
            {
                result.Mode = HostMode.Bridge;
                return result;
            }

            values.TryGetValue("env", out var envName);
            if (!EnvironmentTable.TryParse(envName, out var environment))
            {
                return result;
            }

            result.Mode = HostMode.Navigate;
            result.Token = token;
            result.Environment = environment;
            if (values.TryGetValue("return", out var returnUrl) && IsAllowedReturn(returnUrl, extraOrigins))
            {
                result.ReturnUrl = returnUrl;
            }

            return result;
        }

        private static string Decode(string value)
        {
            try
            {
                return Uri.UnescapeDataString(value);
            }
            catch (UriFormatException)
            {
                return value;
            }
        }

        private static bool IsAllowedReturn(string url, IEnumerable<string> extraOrigins)
        {
            var schemeEnd = url.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0)
            {
                return false;
            }

            var originEnd = url.IndexOfAny(new[] { '/', '?', '#' }, schemeEnd + 3);
            var origin = originEnd < 0 ? url : url.Substring(0, originEnd);
            return HostOrigins.IsAllowed(origin, extraOrigins);
        }
    }
}
