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
        public void StoreThenLoad_ReturnsSameSlot()
        {
            var save = new MemoryGameSave();
            Assert.IsNull(save.Load());

            save.Store(new GameSaveSlot { Version = 3, MergeRank = 42, Json = "{\"a\":1}" });

            var slot = save.Load();
            Assert.AreEqual(3, slot.Version);
            Assert.AreEqual(42, slot.MergeRank);
            Assert.AreEqual("{\"a\":1}", slot.Json);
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
        public void ConfiguredResult_IsReturnedWithoutGrant()
        {
            var entitlements = new FakeEntitlements(new FakePlayerContext()) { ResultToReturn = PurchaseResult.Cancelled };
            PurchaseResult? result = null;

            entitlements.Purchase("full", r => result = r);

            Assert.AreEqual(PurchaseResult.Cancelled, result);
            Assert.IsFalse(entitlements.Has("full"));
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

            public void Launch(IGameHost host, RectTransform root) => Calls.Add("Launch");
            public void SetPaused(bool paused) => Calls.Add($"SetPaused({paused})");
            public void End() => Calls.Add("End");
        }

        [Test]
        public void RequestExit_RaisesExitRequested()
        {
            var host = new FakeGameHost();
            var raised = 0;
            host.ExitRequested += () => raised++;

            host.RequestExit();

            Assert.AreEqual(1, raised);
        }

        [Test]
        public void RequestSignIn_RaisesEventAndClearsGuest()
        {
            var host = new FakeGameHost();
            host.FakePlayer.IsGuest = true;
            var raised = 0;
            host.SignInRequested += () => raised++;

            Assert.IsTrue(host.Entitlements.GetProduct("full").NeedsSignIn);
            host.RequestSignIn();

            Assert.AreEqual(1, raised);
            Assert.IsFalse(host.Player.IsGuest);
            Assert.IsFalse(host.Entitlements.GetProduct("full").NeedsSignIn);
        }

        [Test]
        public void Lifecycle_CallsGameInOrder()
        {
            var host = new FakeGameHost();
            var game = new Game();

            host.Launch(game, null);
            host.SetPaused(true);
            host.SetPaused(false);
            host.End();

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
            CollectionAssert.AreEqual(new[] { "A" }, table.Keys.ToArray());
        }

        [Test]
        public void EmptyEnglishAndLanguage_ReportsFalse()
        {
            var table = LocalizationTable.Parse("Key,English,Russian\nA,,\n");

            Assert.IsFalse(table.TryGet("A", "Russian", out _));
        }

        [Test]
        public void BomAndEmptyInput_AreHandled()
        {
            var table = LocalizationTable.Parse("﻿Key,English\nA,Hello");
            Assert.IsTrue(table.TryGet("A", "English", out var text));
            Assert.AreEqual("Hello", text);
            Assert.IsFalse(LocalizationTable.Parse("").TryGet("A", "English", out _));
            Assert.IsFalse(LocalizationTable.Parse(null).TryGet("A", "English", out _));
        }
    }
}
