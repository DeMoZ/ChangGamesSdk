using System.Linq;
using KruChaang.Games.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace KruChaang.Games.Tests
{
    public class MemoryGameSaveTests
    {
        [Test]
        public void StoreThenLoad_ReturnsCopyOfStoredSlot()
        {
            var save = new MemoryGameSave();
            var empty = save.Load();
            Assert.IsNotNull(empty);
            Assert.IsNull(empty.Json);

            var original = new GameSaveSlot { Version = 3, MergeRank = 5000000000L, Json = "{\"a\":1}" };
            save.Store(original);
            original.Version = 9;
            original.MergeRank = 1;
            original.Json = "changed";

            var slot = save.Load();
            Assert.AreEqual(3, slot.Version);
            Assert.AreEqual(5000000000L, slot.MergeRank);
            Assert.AreEqual("{\"a\":1}", slot.Json);

            slot.Version = 7;
            slot.MergeRank = 2;
            slot.Json = "mutated";

            var again = save.Load();
            Assert.AreEqual(3, again.Version);
            Assert.AreEqual(5000000000L, again.MergeRank);
            Assert.AreEqual("{\"a\":1}", again.Json);
        }

        [Test]
        public void Flush_IsCounted()
        {
            var save = new MemoryGameSave();
            save.Flush();
            Assert.AreEqual(1, save.FlushCount);
        }
    }

    public class FakeEntitlementsTests
    {
        [Test]
        public void GrantAndRevoke_RaiseChangedAndHasFollows()
        {
            var entitlements = new FakeEntitlements(new FakePlayerContext());
            var raised = 0;
            string last = null;
            entitlements.Changed += id =>
            {
                raised++;
                last = id;
            };

            entitlements.Grant("full");
            Assert.IsTrue(entitlements.Has("full"));
            Assert.AreEqual(1, raised);
            Assert.AreEqual("full", last);

            entitlements.Revoke("full");
            Assert.IsFalse(entitlements.Has("full"));
            Assert.AreEqual(2, raised);
        }

        [Test]
        public void Guest_NeedsSignInAndPurchaseReturnsNeedsSignIn()
        {
            var player = new FakePlayerContext { IsGuest = true };
            var entitlements = new FakeEntitlements(player);
            PurchaseResult? result = null;

            Assert.IsTrue(entitlements.GetProduct("full").NeedsSignIn);
            entitlements.Purchase("full", r => result = r);

            Assert.AreEqual(PurchaseResult.NeedsSignIn, result);
            Assert.IsFalse(entitlements.Has("full"));
        }

        [Test]
        public void SignedIn_PurchaseSucceedsAndGrants()
        {
            var entitlements = new FakeEntitlements(new FakePlayerContext());
            PurchaseResult? result = null;

            Assert.IsFalse(entitlements.GetProduct("full").NeedsSignIn);
            entitlements.Purchase("full", r => result = r);

            Assert.AreEqual(PurchaseResult.Success, result);
            Assert.IsTrue(entitlements.Has("full"));
        }

        [Test]
        public void CannotPurchase_ReturnsNotAvailableWithoutGrant()
        {
            var entitlements = new FakeEntitlements(new FakePlayerContext()) { CanPurchase = false };
            PurchaseResult? result = null;

            entitlements.Purchase("full", r => result = r);

            Assert.AreEqual(PurchaseResult.NotAvailable, result);
            Assert.IsFalse(entitlements.Has("full"));
        }

        [Test]
        public void ConfiguredResult_IsReturnedWithoutGrant()
        {
            var entitlements = new FakeEntitlements(new FakePlayerContext()) { ResultToReturn = PurchaseResult.Cancelled };
            PurchaseResult? result = null;

            entitlements.Purchase("full", r => result = r);

            Assert.AreEqual(PurchaseResult.Cancelled, result);
            Assert.IsFalse(entitlements.Has("full"));
        }
    }

    public class FakeAudioThemeTests
    {
        [Test]
        public void FakeAudio_CountsPlaysAndKeepsLastClip()
        {
            var audio = new FakeAudio();
            var clip = AudioClip.Create("c", 1, 1, 44100, false);

            audio.PlayOneShot(clip, 1f);
            audio.PlayOneShot(null, 0.5f);
            audio.Muted = true;

            Assert.AreEqual(2, audio.PlayCount);
            Assert.IsNull(audio.LastClip);
            Assert.IsTrue(audio.Muted);
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void FakeTheme_ColorsDifferAndFontsReadWithoutThrowingAndAreTheSame()
        {
            var theme = new FakeTheme();

            Assert.AreNotEqual(theme.Surface, theme.Text);
            Assert.AreNotEqual(theme.Positive, theme.Negative);
            Assert.DoesNotThrow(() => _ = theme.Font);
            Assert.AreSame(theme.Font, theme.BoldFont);
        }
    }

    public class FakeQuestionSessionTests
    {
        private GameObject _root;
        private RectTransform _area;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Area", typeof(RectTransform));
            _area = (RectTransform)_root.transform;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void AnswerNext_RaisesOneAnsweredAndCloseRaisesOneClosed()
        {
            var service = new FakeQuestionService();
            var session = service.Open(new QuestionPreset { Kind = QuestionKind.SelectWord }, _area);
            var answers = new System.Collections.Generic.List<AnswerResult>();
            var closed = 0;
            session.Answered += answers.Add;
            session.Closed += () => closed++;

            service.AnswerNext(true);
            Assert.AreEqual(1, answers.Count);
            Assert.IsTrue(answers[0].IsCorrect);
            Assert.AreEqual(QuestionKind.SelectWord, answers[0].Kind);
            Assert.IsTrue(session.IsOpen);

            service.CloseFromTest();
            service.CloseFromTest();
            Assert.AreEqual(1, closed);
            Assert.IsFalse(session.IsOpen);
        }

        [Test]
        public void PanelButtons_RaiseEvents()
        {
            var service = new FakeQuestionService();
            var session = service.Open(new QuestionPreset { Kind = QuestionKind.BuildSentence, WordsToPlace = 2 }, _area);
            var results = new System.Collections.Generic.List<bool>();
            var closed = 0;
            session.Answered += r => results.Add(r.IsCorrect);
            session.Closed += () => closed++;

            var buttons = _area.GetComponentsInChildren<Button>();
            Assert.AreEqual(3, buttons.Length);
            buttons.Single(b => b.name == "RightButton").onClick.Invoke();
            buttons.Single(b => b.name == "WrongButton").onClick.Invoke();
            buttons.Single(b => b.name == "CloseButton").onClick.Invoke();

            CollectionAssert.AreEqual(new[] { true, false }, results);
            Assert.AreEqual(1, closed);
            Assert.AreEqual(0, _area.childCount);
        }

        [Test]
        public void Availability_DefaultsToAvailableAndFollowsTable()
        {
            var service = new FakeQuestionService();
            var preset = new QuestionPreset { Kind = QuestionKind.BuildSentence, WordsToPlace = 4 };

            Assert.IsTrue(service.GetAvailability(preset).IsAvailable);

            service.SetAvailability(preset, new QuestionAvailability(QuestionAvailabilityState.NeedsPlayedSentences, 4));
            var availability = service.GetAvailability(preset);
            Assert.AreEqual(QuestionAvailabilityState.NeedsPlayedSentences, availability.State);
            Assert.AreEqual(4, availability.MinWords);
        }

        [Test]
        public void Open_ReturnsNullForUnavailablePreset()
        {
            var service = new FakeQuestionService();
            var preset = new QuestionPreset { Kind = QuestionKind.BuildSentence };
            service.SetAvailability(preset, new QuestionAvailability(QuestionAvailabilityState.Unsupported));

            Assert.IsNull(service.Open(preset, _area));
            Assert.IsNull(service.LastSession);
            Assert.AreEqual(0, _area.childCount);
        }

        [Test]
        public void OpeningSecondSession_ClosesFirst()
        {
            var service = new FakeQuestionService();
            var first = service.Open(new QuestionPreset(), _area);
            service.Open(new QuestionPreset(), _area);

            Assert.IsFalse(first.IsOpen);
        }
    }

    public class FakeGameHostTests
    {
        private class Game : IMinigame
        {
            public readonly System.Collections.Generic.List<string> Calls = new System.Collections.Generic.List<string>();

            public bool ExitInEnd;
            public bool? GuestInEnd;

            private IGameHost _host;

            public void Launch(IGameHost host, RectTransform root)
            {
                _host = host;
                Calls.Add("Launch");
            }

            public void ExitFromGame() => _host.RequestExit();

            public void SetPaused(bool paused) => Calls.Add($"SetPaused({paused})");

            public void End()
            {
                Calls.Add("End");
                GuestInEnd = _host.Player.IsGuest;
                if (ExitInEnd)
                {
                    _host.RequestExit();
                }
            }
        }

        [Test]
        public void RequestExit_ClosesSessionEndsGameFlushesAndRaises()
        {
            var host = new FakeGameHost();
            var game = new Game();
            var area = new GameObject("Area", typeof(RectTransform));
            host.Launch(game, (RectTransform)area.transform);
            var session = host.Questions.Open(new QuestionPreset(), (RectTransform)area.transform);
            var raised = 0;
            host.ExitRequested += () => raised++;

            game.ExitFromGame();

            Assert.IsFalse(session.IsOpen);
            CollectionAssert.Contains(game.Calls, "End");
            Assert.AreEqual(1, host.FakeSave.FlushCount);
            Assert.AreEqual(1, raised);
            Object.DestroyImmediate(area);
        }

        [Test]
        public void RequestExit_CalledTwice_EndsGameOnce()
        {
            var host = new FakeGameHost();
            var game = new Game();
            var area = new GameObject("Area", typeof(RectTransform));
            host.Launch(game, (RectTransform)area.transform);
            var session = host.Questions.Open(new QuestionPreset(), (RectTransform)area.transform);
            var raised = 0;
            host.ExitRequested += () => raised++;

            game.ExitFromGame();
            game.ExitFromGame();

            Assert.IsFalse(session.IsOpen);
            Assert.AreEqual(1, host.FakeSave.FlushCount);
            CollectionAssert.AreEqual(new[] { "Launch", "End" }, game.Calls);
            Assert.AreEqual(1, raised);
            Object.DestroyImmediate(area);
        }

        [Test]
        public void RequestExit_FromSessionClosedHandler_EndsGameOnce()
        {
            var host = new FakeGameHost();
            var game = new Game();
            var area = new GameObject("Area", typeof(RectTransform));
            host.Launch(game, (RectTransform)area.transform);
            var session = host.Questions.Open(new QuestionPreset(), (RectTransform)area.transform);
            session.Closed += host.RequestExit;
            var raised = 0;
            host.ExitRequested += () => raised++;

            game.ExitFromGame();

            CollectionAssert.AreEqual(new[] { "Launch", "End" }, game.Calls);
            Assert.AreEqual(1, raised);
            Object.DestroyImmediate(area);
        }

        [Test]
        public void RequestExit_FromInsideEnd_RaisesOnceWithoutRecursion()
        {
            var host = new FakeGameHost();
            var game = new Game { ExitInEnd = true };
            host.Launch(game, null);
            var raised = 0;
            host.ExitRequested += () => raised++;

            game.ExitFromGame();

            CollectionAssert.AreEqual(new[] { "Launch", "End" }, game.Calls);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void RequestSignIn_AsGuest_ClearsGuestRaisesAndEndsGame()
        {
            var host = new FakeGameHost();
            var game = new Game();
            host.Launch(game, null);
            host.FakePlayer.IsGuest = true;
            var raised = 0;
            var order = new System.Collections.Generic.List<string>();
            host.ExitRequested += () => order.Add("Exit");
            host.SignInRequested += () =>
            {
                raised++;
                order.Add("SignIn");
            };

            Assert.IsTrue(host.Entitlements.GetProduct("full").NeedsSignIn);
            host.RequestSignIn();

            CollectionAssert.AreEqual(new[] { "Exit", "SignIn" }, order);
            CollectionAssert.AreEqual(new[] { "Launch", "End" }, game.Calls);
            Assert.AreEqual(1, raised);
            Assert.IsFalse(host.Player.IsGuest);
            Assert.IsFalse(host.Entitlements.GetProduct("full").NeedsSignIn);
            Assert.AreEqual(true, game.GuestInEnd);
        }

        [Test]
        public void RequestSignIn_NotGuest_DoesNothing()
        {
            var host = new FakeGameHost();
            var game = new Game();
            host.Launch(game, null);
            var raised = 0;
            var exits = 0;
            host.SignInRequested += () => raised++;
            host.ExitRequested += () => exits++;

            host.RequestSignIn();

            Assert.AreEqual(0, raised);
            Assert.AreEqual(0, exits);
            CollectionAssert.DoesNotContain(game.Calls, "End");
        }

        [Test]
        public void Lifecycle_CallsGameInOrder()
        {
            var host = new FakeGameHost();
            var game = new Game();

            host.Launch(game, null);
            host.SetPaused(true);
            host.SetPaused(false);
            game.ExitFromGame();

            CollectionAssert.AreEqual(new[] { "Launch", "SetPaused(True)", "SetPaused(False)", "End" }, game.Calls);
        }

        [Test]
        public void FakeLocalization_UsesTableThenFallback()
        {
            var table = LocalizationTable.Parse("Key,English,Russian\nA,Hello,Привет\n");
            var localization = new FakeLocalization(table, "Russian");
            var changed = 0;
            localization.Changed += () => changed++;

            Assert.AreEqual("Привет", localization.Get("A", "x"));
            Assert.AreEqual("fb", localization.Get("Missing", "fb"));
            localization.SetLanguage("English");
            Assert.AreEqual("Hello", localization.Get("A", "x"));
            localization.RaiseChanged();
            Assert.AreEqual(2, changed);
            Assert.AreEqual("fb", new FakeLocalization().Get("A", "fb"));
        }
    }

    public class LocalizationTableTests
    {
        [Test]
        public void QuotedField_WithCommaQuotesAndLineBreak()
        {
            var csv = "Key,English,Russian\r\nGreeting,Hello,\"Привет, \"\"мир\"\"\nвторая строка\"\r\nOther,Bye,Пока\r\n";
            var table = LocalizationTable.Parse(csv);

            Assert.IsTrue(table.TryGet("Greeting", "Russian", out var text));
            Assert.AreEqual("Привет, \"мир\"\nвторая строка", text);
            Assert.IsTrue(table.TryGet("Other", "Russian", out text));
            Assert.AreEqual("Пока", text);
        }

        [Test]
        public void MissingColumnOrEmptyCell_FallsBackToEnglish()
        {
            var table = LocalizationTable.Parse("Key,English,Russian,German\nA,Hello,,\nB,Bye,Пока,\n");

            Assert.IsTrue(table.TryGet("A", "Russian", out var text));
            Assert.AreEqual("Hello", text);
            Assert.IsTrue(table.TryGet("A", "Thai", out text));
            Assert.AreEqual("Hello", text);
            Assert.IsTrue(table.TryGet("B", "German", out text));
            Assert.AreEqual("Bye", text);
        }

        [Test]
        public void MissingKey_ReportsFalse()
        {
            var table = LocalizationTable.Parse("Key,English\nA,Hello\n");

            Assert.IsFalse(table.TryGet("Nope", "English", out var text));
            Assert.IsNull(text);
            Assert.IsFalse(table.TryGet(null, "English", out text));
            Assert.IsNull(text);
            CollectionAssert.AreEqual(new[] { "A" }, table.Keys.ToArray());
        }

        [Test]
        public void EmptyEnglishAndLanguage_ReportsFalse()
        {
            var table = LocalizationTable.Parse("Key,English,Russian\nA,,\n");

            Assert.IsFalse(table.TryGet("A", "Russian", out var text));
            Assert.IsNull(text);
        }

        [Test]
        public void BomAndEmptyInput_AreHandled()
        {
            var table = LocalizationTable.Parse("\uFEFFKey,English\nA,Hello");
            Assert.IsTrue(table.TryGet("A", "English", out var text));
            Assert.AreEqual("Hello", text);
            Assert.IsFalse(LocalizationTable.Parse("").TryGet("A", "English", out _));
            Assert.IsFalse(LocalizationTable.Parse(null).TryGet("A", "English", out _));
        }
    }
}
