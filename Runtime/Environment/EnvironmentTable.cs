using System;

namespace KruChaang.Games
{
    public static class EnvironmentTable
    {
        public static bool TryParse(string wireName, out GameEnvironment environment)
        {
            switch (wireName)
            {
                case "dev":
                    environment = GameEnvironment.Dev;
                    return true;
                case "staging":
                    environment = GameEnvironment.Staging;
                    return true;
                case "production":
                    environment = GameEnvironment.Production;
                    return true;
                default:
                    environment = GameEnvironment.Production;
                    return false;
            }
        }

        public static string ToWireName(GameEnvironment environment)
        {
            switch (environment)
            {
                case GameEnvironment.Dev:
                    return "dev";
                case GameEnvironment.Staging:
                    return "staging";
                default:
                    return "production";
            }
        }

        public static string ApiUrl(GameEnvironment environment)
        {
            return environment == GameEnvironment.Dev
                ? "https://dev-api.kruchaang.win"
                : "https://api.kruchaang.win";
        }

        public static string ContentUrl(GameEnvironment environment)
        {
            return $"https://content.kruchaang.win/{ToWireName(environment)}/";
        }

        public static string ChangUrl(GameEnvironment environment)
        {
            switch (environment)
            {
                case GameEnvironment.Dev:
                    return "https://dev.kruchaang.win/";
                case GameEnvironment.Staging:
                    return "https://staging.kruchaang.win/";
                default:
                    return "https://kruchaang.win/";
            }
        }

        public static GameEnvironment FromHostname(string hostname)
        {
            if (string.IsNullOrEmpty(hostname))
            {
                return GameEnvironment.Production;
            }

            var host = hostname.ToLowerInvariant();
            if (host == "localhost" || host == "127.0.0.1")
            {
                return GameEnvironment.Dev;
            }

            var firstLabel = host.Split('.')[0];
            return firstLabel.StartsWith("dev-", StringComparison.Ordinal)
                ? GameEnvironment.Dev
                : GameEnvironment.Production;
        }
    }
}
