using System;
using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class PlayerSessionStandaloneTests
    {
        private static (ProtocolBridge bridge, HostStartResult start) CreateStandalone(string hostname = null)
        {
            var transport = new RecordingTransport { Channel = HostChannel.None, Hostname = hostname };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse(null, null), 0.0);
            return (bridge, bridge.Result);
        }

        [Test]
        public void Standalone_DevHostname_InitializesDev()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth();

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            Assert.IsFalse(session.IsHosted);
            Assert.AreEqual(GameEnvironment.Dev, session.Environment);
            Assert.AreEqual("dev", auth.InitializedEnvironment);
            Assert.AreEqual("https://dev-api.kruchaang.win", session.ApiUrl);
            Assert.AreEqual("https://content.kruchaang.win/dev/", session.ContentUrl);
        }

        [Test]
        public void Standalone_ProductionHostname_InitializesProduction()
        {
            var (bridge, start) = CreateStandalone("mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth();

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            Assert.AreEqual(GameEnvironment.Production, session.Environment);
            Assert.AreEqual("production", auth.InitializedEnvironment);
            Assert.AreEqual("https://api.kruchaang.win", session.ApiUrl);
            Assert.AreEqual("https://content.kruchaang.win/production/", session.ContentUrl);
        }

        [Test]
        public void Standalone_NoHostname_UsesEditorEnvironment()
        {
            var (bridge, start) = CreateStandalone(null);
            var auth = new FakeStandaloneAuth();

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                EditorEnvironment = GameEnvironment.Staging,
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            Assert.AreEqual(GameEnvironment.Staging, session.Environment);
            Assert.AreEqual("staging", auth.InitializedEnvironment);
        }

        [Test]
        public void Standalone_CachedSession_SignedInWithoutLogin()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { SessionTokenExists = true, CachedPlayerId = "p-cached", CachedIsGuest = false };

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.IsFalse(session.IsGuest);
            Assert.AreEqual("p-cached", session.PlayerId);
            Assert.AreEqual(1, auth.SignInAnonymouslyCalls);
        }

        [Test]
        public void Standalone_NoCachedSession_NeedsSignIn()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { SessionTokenExists = false };

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            Assert.AreEqual(SessionState.NeedsSignIn, session.State);
            Assert.AreEqual(0, auth.SignInAnonymouslyCalls);
        }

        [Test]
        public void SignInAsGuest_SignedInAndIsGuest()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth();
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignInAsGuestAsync().Wait();

            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.IsTrue(session.IsGuest);
            Assert.AreEqual("guest-player", session.PlayerId);
        }

        [Test]
        public void SignInWithGoogle_SignedInNotGuest()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth();
            var google = new FakeGoogleIdTokenSource();
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignInWithGoogleAsync().Wait();

            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.IsFalse(session.IsGuest);
            Assert.AreEqual("google-player", session.PlayerId);
            Assert.AreEqual("web-client-id", google.LastClientId);
        }

        [Test]
        public void SignInWithGoogle_PopupCancelled_StaysNeedsSignInWithoutError()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth();
            var google = new FakeGoogleIdTokenSource { NextResult = new GoogleIdTokenResult(GoogleSignInStatus.Cancelled) };
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            var task = session.SignInWithGoogleAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(SessionState.NeedsSignIn, session.State);
            Assert.AreEqual(0, auth.SignInWithGoogleCalls);
        }

        [Test]
        public void SignInWithGoogle_NoClientId_Throws()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = new FakeStandaloneAuth(),
                GoogleIdTokenSource = new FakeGoogleIdTokenSource(),
                Delay = new ImmediateDelay()
            }).Result;

            var task = session.SignInWithGoogleAsync();

            Assert.IsTrue(task.IsFaulted);
            Assert.IsInstanceOf<InvalidOperationException>(task.Exception.InnerException);
        }

        [Test]
        public void ContinueWithGoogle_Guest_LinksAndKeepsPlayerId()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { GuestPlayerId = "guest-42" };
            var google = new FakeGoogleIdTokenSource();
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignInAsGuestAsync().Wait();
            session.ContinueWithGoogleAsync().Wait();

            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.IsFalse(session.IsGuest);
            Assert.AreEqual("guest-42", session.PlayerId);
            Assert.AreEqual(1, auth.LinkWithGoogleCalls);
            Assert.AreEqual(0, auth.SignOutCalls);
        }

        [Test]
        public void ContinueWithGoogle_AlreadyLinked_SwitchesToGooglePlayer()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth
            {
                GuestPlayerId = "guest-42",
                GooglePlayerId = "existing-google-99",
                LinkReturnsAlreadyLinked = true
            };
            var google = new FakeGoogleIdTokenSource();
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignInAsGuestAsync().Wait();
            session.ContinueWithGoogleAsync().Wait();

            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.IsFalse(session.IsGuest);
            Assert.AreEqual("existing-google-99", session.PlayerId);
            Assert.AreEqual(1, auth.LinkWithGoogleCalls);
            Assert.AreEqual(1, auth.SignOutCalls);
            Assert.IsTrue(auth.LastSignOutClearedCredentials);
            Assert.AreEqual(1, auth.SignInWithGoogleCalls);
        }

        [Test]
        public void SignOut_ClearsSessionAndNeedsSignIn()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { SessionTokenExists = true };
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignOut();

            Assert.AreEqual(SessionState.NeedsSignIn, session.State);
            Assert.IsFalse(auth.SessionTokenExists);
            Assert.AreEqual(1, auth.SignOutCalls);
            Assert.IsTrue(auth.LastSignOutClearedCredentials);
        }

        [Test]
        public void Standalone_401Once_SignsInFromCacheAndRetries()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { SessionTokenExists = true, NextAccessToken = "first-tok" };
            var http = new ScriptedHttpTransport();
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            auth.NextAccessToken = "second-tok";
            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("p1", player.PlayerId);
            Assert.AreEqual(2, auth.SignInAnonymouslyCalls);
            Assert.AreEqual(1, auth.SignOutCalls);
            Assert.IsFalse(auth.LastSignOutClearedCredentials);
            Assert.AreEqual("Bearer first-tok", http.Requests[0].Headers["Authorization"]);
            Assert.AreEqual("Bearer second-tok", http.Requests[1].Headers["Authorization"]);
        }

        [Test]
        public void Standalone_401Twice_ClearsSessionAndAllowsSignInAgain()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { SessionTokenExists = true, NextAccessToken = "first-tok" };
            var google = new FakeGoogleIdTokenSource();
            var http = new ScriptedHttpTransport();
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Revoked\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = http,
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            auth.NextAccessToken = "second-tok";
            var failed = session.Backend.GetMeAsync();

            Assert.IsTrue(failed.IsFaulted);
            Assert.AreEqual(SessionState.NeedsSignIn, session.State);
            Assert.IsFalse(auth.IsSignedIn);
            Assert.IsFalse(auth.SessionTokenExists);
            Assert.IsTrue(auth.LastSignOutClearedCredentials);

            session.SignInWithGoogleAsync().Wait();
            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.IsTrue(auth.IsSignedIn);
            Assert.IsFalse(session.IsGuest);
        }

        [Test]
        public void Standalone_401Refresh_PreservesGuestPlayerIdAndGuestFlag()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { GuestPlayerId = "guest-player" };
            var http = new ScriptedHttpTransport();
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(200, "{\"playerId\":\"guest-player\",\"env\":\"dev\",\"signInProvider\":\"anonymous\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                StandaloneAuth = auth,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignInAsGuestAsync().Wait();
            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("guest-player", player.PlayerId);
            Assert.AreEqual("guest-player", session.PlayerId);
            Assert.IsTrue(session.IsGuest);
            Assert.IsTrue(auth.IsGuest);
        }

        [Test]
        public void Standalone_401Refresh_PreservesGoogleAndLinkedIdentity()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth { GuestPlayerId = "guest-77", GooglePlayerId = "google-player" };
            var google = new FakeGoogleIdTokenSource();
            var http = new ScriptedHttpTransport();
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(200, "{\"playerId\":\"guest-77\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(200, "{\"playerId\":\"google-player\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = http,
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            session.SignInAsGuestAsync().Wait();
            session.ContinueWithGoogleAsync().Wait();
            session.Backend.GetMeAsync().Wait();

            Assert.AreEqual("guest-77", session.PlayerId);
            Assert.IsFalse(session.IsGuest);
            Assert.IsFalse(auth.IsGuest);

            session.SignOut();
            session.SignInWithGoogleAsync().Wait();
            session.Backend.GetMeAsync().Wait();

            Assert.AreEqual("google-player", session.PlayerId);
            Assert.IsFalse(session.IsGuest);
            Assert.IsFalse(auth.IsGuest);
        }

        [Test]
        public void Changed_RaisedOnEveryStateChange()
        {
            var (bridge, start) = CreateStandalone("dev-mytharmy.kruchaang.win");
            var auth = new FakeStandaloneAuth();
            var google = new FakeGoogleIdTokenSource();
            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GoogleWebClientId = "web-client-id",
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                GoogleIdTokenSource = google,
                Delay = new ImmediateDelay()
            }).Result;

            var changes = 0;
            session.Changed += () => changes++;

            session.SignInAsGuestAsync().Wait();
            session.ContinueWithGoogleAsync().Wait();
            session.SignOut();
            session.SignInWithGoogleAsync().Wait();

            Assert.AreEqual(4, changes);
        }
    }
}
