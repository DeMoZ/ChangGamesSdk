using System;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public sealed class LaunchInfo
    {
        public string Token { get; internal set; }
        public GameEnvironment Environment { get; internal set; }
        public string ApiUrl { get; internal set; }
        public string ContentUrl { get; internal set; }
        public string UiLanguage { get; internal set; }
        public string LearnLanguage { get; internal set; }
        public string Platform { get; internal set; } = "webgl";
        public SafeArea SafeArea { get; internal set; }
        public bool Muted { get; internal set; }
        public bool IsGuest { get; internal set; }

        public static bool TryParse(JObject payload, out LaunchInfo info)
        {
            info = null;
            if (payload == null)
            {
                return false;
            }

            var token = ReadString(payload, "token");
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            if (!EnvironmentTable.TryParse(ReadString(payload, "env"), out var environment))
            {
                return false;
            }

            var apiUrl = ReadString(payload, "apiUrl");
            var contentUrl = ReadString(payload, "contentUrl");
            if (!IsHttps(apiUrl) || !IsHttps(contentUrl))
            {
                return false;
            }

            info = new LaunchInfo
            {
                Token = token,
                Environment = environment,
                ApiUrl = apiUrl,
                ContentUrl = contentUrl,
                UiLanguage = ReadString(payload, "uiLang"),
                LearnLanguage = ReadString(payload, "learnLang"),
                SafeArea = SafeArea.From(payload["safeArea"]),
                Muted = ReadBool(payload, "muted"),
                IsGuest = ReadBool(payload, "isGuest")
            };
            var platform = ReadString(payload, "platform");
            if (!string.IsNullOrEmpty(platform))
            {
                info.Platform = platform;
            }

            return true;
        }

        internal static LaunchInfo FromNavigate(HostFragment fragment)
        {
            var environment = fragment.Environment ?? GameEnvironment.Production;
            return new LaunchInfo
            {
                Token = fragment.Token,
                Environment = environment,
                ApiUrl = EnvironmentTable.ApiUrl(environment),
                ContentUrl = EnvironmentTable.ContentUrl(environment)
            };
        }

        public override string ToString()
        {
            return $"LaunchInfo env={EnvironmentTable.ToWireName(Environment)} api={ApiUrl} content={ContentUrl} " +
                   $"ui={UiLanguage} learn={LearnLanguage} platform={Platform} muted={Muted} guest={IsGuest}";
        }

        private static string ReadString(JObject payload, string name)
        {
            return payload[name] is JValue value && value.Type == JTokenType.String ? (string)value : null;
        }

        private static bool ReadBool(JObject payload, string name)
        {
            return payload[name] is JValue value && value.Type == JTokenType.Boolean && (bool)value;
        }

        private static bool IsHttps(string url)
        {
            return !string.IsNullOrEmpty(url)
                   && Uri.TryCreate(url, UriKind.Absolute, out var uri)
                   && uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
