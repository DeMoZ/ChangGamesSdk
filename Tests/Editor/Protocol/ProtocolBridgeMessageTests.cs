using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ProtocolBridgeMessageTests : BridgeTestBase
    {
        [Test]
        public void Pause_RaisesPaused()
        {
            BeginHosted();
            var paused = 0;
            Bridge.Paused += () => paused++;
            Transport.Deliver(Message("pause"));
            Assert.AreEqual(1, paused);
        }

        [Test]
        public void Resume_RaisesResumed()
        {
            BeginHosted();
            var resumed = 0;
            Bridge.Resumed += () => resumed++;
            Transport.Deliver(Message("resume"));
            Assert.AreEqual(1, resumed);
        }

        [Test]
        public void PauseBeforeLaunch_Ignored()
        {
            Begin("#host=chang&v=1");
            var paused = 0;
            Bridge.Paused += () => paused++;
            Transport.Deliver(Message("pause"));
            Assert.AreEqual(0, paused);
        }

        [Test]
        public void Back_RaisesBackRequested()
        {
            BeginHosted();
            var backs = 0;
            Bridge.BackRequested += () => backs++;
            Transport.Deliver(Message("back"));
            Assert.AreEqual(1, backs);
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void Back_ThrowingHandler_NextMessageStillProcessed()
        {
            BeginHosted();
            var paused = 0;
            Bridge.BackRequested += () => throw new System.InvalidOperationException("handler failed");
            Bridge.Paused += () => paused++;
            Assert.Throws<System.InvalidOperationException>(() => Transport.Deliver(Message("back")));
            Transport.Deliver(Message("pause"));
            Assert.AreEqual(1, paused);
        }

        [Test]
        public void Back_NoHandler_SendsExitWithReasonBack()
        {
            BeginHosted();
            Transport.Deliver(Message("back"));
            var exits = Transport.SentEnvelopes("exit");
            Assert.AreEqual(1, exits.Count);
            Assert.AreEqual("back", (string)exits[0].Payload["reason"]);
        }

        [Test]
        public void BackBeforeLaunch_Ignored()
        {
            Begin("#host=chang&v=1");
            Transport.Sent.Clear();
            Transport.Deliver(Message("back"));
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void NotJson_Ignored()
        {
            BeginHosted();
            Transport.Deliver("hello");
            Assert.AreEqual(0, Transport.Sent.Count);
            Assert.IsTrue(Bridge.IsHosted);
        }

        [Test]
        public void UnknownType_NoId_Ignored()
        {
            BeginHosted();
            Transport.Deliver(Message("theme.changed"));
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void UnknownType_WithId_RepliesUnknownTypeError()
        {
            BeginHosted();
            Transport.Deliver(Message("theme.changed", "h7"));
            var errors = Transport.SentEnvelopes("error");
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual("unknown-type", (string)errors[0].Payload["code"]);
            Assert.AreEqual("h7", (string)errors[0].Payload["replyTo"]);
            Assert.AreEqual(Dev, Transport.Sent[0].Value);
        }

        [Test]
        public void WrongVersion_NoId_Ignored()
        {
            BeginHosted();
            Transport.Deliver(Message("pause", null, null, 2));
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void WrongVersion_WithId_RepliesUnsupportedVersionError()
        {
            BeginHosted();
            Transport.Deliver(Message("pause", "h1", null, 2));
            var errors = Transport.SentEnvelopes("error");
            Assert.AreEqual("unsupported-version", (string)errors[0].Payload["code"]);
            Assert.AreEqual("h1", (string)errors[0].Payload["replyTo"]);
        }

        [Test]
        public void WrongVersionPause_DoesNotPause()
        {
            BeginHosted();
            var paused = 0;
            Bridge.Paused += () => paused++;
            Transport.Deliver(Message("pause", null, null, 2));
            Assert.AreEqual(0, paused);
        }

        [Test]
        public void Exit_Hosted_SendsExitWithReason()
        {
            BeginHosted();
            Assert.IsTrue(Bridge.Exit("player"));
            var exits = Transport.SentEnvelopes("exit");
            Assert.AreEqual("player", (string)exits[0].Payload["reason"]);
            Assert.IsNull(exits[0].Id);
        }

        [Test]
        public void Exit_NoReason_SendsEmptyPayload()
        {
            BeginHosted();
            Bridge.Exit(null);
            Assert.AreEqual(0, Transport.SentEnvelopes("exit")[0].Payload.Count);
        }

        [Test]
        public void Exit_Standalone_ReturnsFalseAndSendsNothing()
        {
            Begin("");
            Assert.IsFalse(Bridge.Exit("player"));
            Assert.AreEqual(0, Transport.Sent.Count);
            Assert.AreEqual(0, Transport.Navigations.Count);
        }

        [Test]
        public void Exit_Navigate_NavigatesToReturnUrl()
        {
            Begin("#host=chang&v=1&token=abc&env=dev&return=https%3A%2F%2Fdev.kruchaang.win%2F%23games");
            Assert.IsTrue(Bridge.Exit("player"));
            Assert.AreEqual("https://dev.kruchaang.win/#games", Transport.Navigations[0]);
            Assert.AreEqual(0, Transport.Sent.Count);
        }

        [Test]
        public void Exit_NavigateWithoutReturn_NavigatesToChangGames()
        {
            Begin("#host=chang&v=1&token=abc&env=staging");
            Bridge.Exit(null);
            Assert.AreEqual("https://staging.kruchaang.win/#games", Transport.Navigations[0]);
        }
    }
}
