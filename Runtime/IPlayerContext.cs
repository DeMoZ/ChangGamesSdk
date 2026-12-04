namespace KruChaang.Games
{
    public interface IPlayerContext
    {
        bool IsGuest { get; }
        string NativeLanguage { get; }
        string LearnLanguage { get; }
    }
}
