using System;
using UnityEngine;

namespace KruChaang.Games.Testing
{
    public class FakeGameHost : IGameHost
    {
        public FakeGameHost(LocalizationTable table = null, string language = "English")
        {
            FakePlayer = new FakePlayerContext();
            FakeSave = new MemoryGameSave();
            FakeQuestions = new FakeQuestionService();
            FakeEntitlements = new FakeEntitlements(FakePlayer);
            FakeLocalization = new FakeLocalization(table, language);
            FakeAudio = new FakeAudio();
            FakeTheme = new FakeTheme();
        }

        public FakePlayerContext FakePlayer { get; }
        public MemoryGameSave FakeSave { get; }
        public FakeQuestionService FakeQuestions { get; }
        public FakeEntitlements FakeEntitlements { get; }
        public FakeLocalization FakeLocalization { get; }
        public FakeAudio FakeAudio { get; }
        public FakeTheme FakeTheme { get; }

        public IMinigame LaunchedGame { get; private set; }

        public IPlayerContext Player => FakePlayer;
        public IGameSave Save => FakeSave;
        public IQuestionService Questions => FakeQuestions;
        public IEntitlements Entitlements => FakeEntitlements;
        public IGameLocalization Localization => FakeLocalization;
        public IGameAudio Audio => FakeAudio;
        public IGameTheme Theme => FakeTheme;

        public event Action ExitRequested;
        public event Action SignInRequested;

        public void Launch(IMinigame game, RectTransform root)
        {
            LaunchedGame = game;
            game.Launch(this, root);
        }

        public void SetPaused(bool paused) => LaunchedGame?.SetPaused(paused);

        public void End()
        {
            var game = LaunchedGame;
            LaunchedGame = null;
            game?.End();
        }

        public void RequestExit()
        {
            var game = LaunchedGame;
            if (game == null)
            {
                return;
            }

            LaunchedGame = null;
            FakeQuestions.LastSession?.Close();
            game.End();
            FakeSave.Flush();
            ExitRequested?.Invoke();
        }

        public void RequestSignIn()
        {
            if (!FakePlayer.IsGuest)
            {
                return;
            }

            FakePlayer.IsGuest = false;
            RequestExit();
            SignInRequested?.Invoke();
        }
    }
}
