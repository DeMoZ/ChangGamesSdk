namespace KruChaang.Games
{
    public interface IGameHost
    {
        IPlayerContext Player { get; }
        IGameSave Save { get; }
        IQuestionService Questions { get; }
        IEntitlements Entitlements { get; }
        IGameLocalization Localization { get; }
        IGameAudio Audio { get; }
        IGameTheme Theme { get; }
        void RequestExit();
        void RequestSignIn();
    }
}
