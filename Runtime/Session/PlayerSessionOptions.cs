using System;

namespace KruChaang.Games
{
    public sealed class PlayerSessionOptions
    {
        public string GameId { get; set; }
        public string GoogleWebClientId { get; set; }
        public GameEnvironment EditorEnvironment { get; set; } = GameEnvironment.Dev;
        public string Hostname { get; set; }
        public IHttpTransport HttpTransport { get; set; }
        public IAudioClipLoader AudioClipLoader { get; set; }
        public IStandaloneAuth StandaloneAuth { get; set; }
        public IGoogleIdTokenSource GoogleIdTokenSource { get; set; }
        public IRealtimeDelay Delay { get; set; }
        public Action<string> Log { get; set; }
        public Func<long> UtcNowUnixSeconds { get; set; }
    }
}
