namespace KruChaang.Games.Testing
{
    public class FakePlayerContext : IPlayerContext
    {
        public bool IsGuest { get; set; }
        public string NativeLanguage { get; set; } = "English";
        public string LearnLanguage { get; set; } = "Thai";
    }
}
