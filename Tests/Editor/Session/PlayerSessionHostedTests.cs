using System;
using KruChaang.Games.Testing;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class PlayerSessionHostedTests
    {
        private const long NowUnix = 1760000000L;

        private static (ProtocolBridge bridge, RecordingTransport transport, HostStartResult start) CreateBridgeHosted(
            string token,
            string env = "dev",
            string apiUrl = "https://dev-api.kruchaang.win",
            string contentUrl = "https://content.kruchaang.win/dev/",
            bool isGuest = false)
        {
            var transport = new RecordingTransport { Channel = HostChannel.Window };
            var bridge = new ProtocolBridge(transport);
            bridge.Start(HostFragment.Parse("#host=chang&v=1", null), 0.0);
            var payload = new JObject
            {
                ["token"] = token,
                ["env"] = env,
                ["apiUrl"] = apiUrl,
                ["contentUrl"] = contentUrl,
                ["uiLang"] = "en",
                ["learnLang"] = "th",
                ["isGuest"] = isGuest
            };
            var launchJson = ProtocolCodec.Serialize(MessageTypes.Launch, null, payload);
            transport.Deliver(launchJson, "https://dev.kruchaang.win", true);
            transport.Sent.Clear();
            return (bridge, transport, bridge.Result);
        }

        private static (ProtocolBridge bridge, RecordingTransport transport, HostStartResult start) CreateNavigateHosted(
            string token,
            string env,
            string returnUrl = null)
        {
            var transport = new RecordingTransport { Channel = HostChannel.None };
            var bridge = new ProtocolBridge(transport);
            var hash = $"#host=chang&v=1&token={Uri.EscapeDataString(token)}&env={env}";
            if (!string.IsNullOrEmpty(returnUrl))
            {
                hash += $"&return={Uri.EscapeDataString(returnUrl)}";
            }

            bridge.Start(HostFragment.Parse(hash, null), 0.0);
            return (bridge, transport, bridge.Result);
        }

        private static void ConfigureAuthReply(RecordingTransport transport, string refreshedToken)
        {
            transport.AutoReply = (t, env, origin) =>
            {
                if (env != null && env.Type == MessageTypes.AuthRefresh)
                {
                    var reply = ProtocolCodec.Serialize(MessageTypes.AuthToken, env.Id, new JObject { ["token"] = refreshedToken });
                    t.Deliver(reply, origin, true);
                }
            };
        }

        [Test]
        public void Hosted_UsesLaunchEnvApiAndContentUrls()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var (bridge, _, start) = CreateBridgeHosted(token, "staging", "https://api.kruchaang.win", "https://content.kruchaang.win/staging/");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            Assert.IsTrue(session.IsHosted);
            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.AreEqual(GameEnvironment.Staging, session.Environment);
            Assert.AreEqual("https://api.kruchaang.win", session.ApiUrl);
            Assert.AreEqual("https://content.kruchaang.win/staging/", session.ContentUrl);
            Assert.AreEqual("en", session.UiLanguage);
            Assert.AreEqual("th", session.LearnLanguage);
        }

        [Test]
        public void Hosted_IsGuestFromLaunch()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var (bridge, _, start) = CreateBridgeHosted(token, isGuest: true);

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            Assert.IsTrue(session.IsGuest);
        }

        [Test]
        public void Hosted_FreshToken_NoAuthRefresh()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3000}}}");
            var (bridge, transport, start) = CreateBridgeHosted(token);
            var http = new ScriptedHttpTransport();
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("p1", player.PlayerId);
            Assert.AreEqual(0, transport.Sent.Count);
            Assert.AreEqual($"Bearer {token}", http.Requests[0].Headers["Authorization"]);
        }

        [Test]
        public void Hosted_TokenUnder5Minutes_AuthRefreshBeforeCall()
        {
            var oldToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 180}}}");
            var freshToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var (bridge, transport, start) = CreateBridgeHosted(oldToken);
            ConfigureAuthReply(transport, freshToken);
            var http = new ScriptedHttpTransport();
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("p1", player.PlayerId);
            Assert.AreEqual(1, transport.Sent.Count);
            Assert.AreEqual(MessageTypes.AuthRefresh, ProtocolCodec.Parse(transport.Sent[0].Key).Type);
            Assert.AreEqual($"Bearer {freshToken}", http.Requests[0].Headers["Authorization"]);
        }

        [Test]
        public void Hosted_UnreadableExp_AuthRefreshBeforeCall()
        {
            var freshToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var (bridge, transport, start) = CreateBridgeHosted("not-a-jwt");
            ConfigureAuthReply(transport, freshToken);
            var http = new ScriptedHttpTransport();
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("p1", player.PlayerId);
            Assert.AreEqual(1, transport.Sent.Count);
            Assert.AreEqual($"Bearer {freshToken}", http.Requests[0].Headers["Authorization"]);
        }

        [Test]
        public void Hosted_401ThenRefreshed200_Succeeds()
        {
            var oldToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var freshToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 7200}}}");
            var (bridge, transport, start) = CreateBridgeHosted(oldToken);
            ConfigureAuthReply(transport, freshToken);
            var http = new ScriptedHttpTransport();
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("p1", player.PlayerId);
            Assert.IsTrue(session.IsHosted);
            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.AreEqual($"Bearer {freshToken}", http.Requests[1].Headers["Authorization"]);
        }

        [Test]
        public void Hosted_401Twice_SwitchesToNeedsSignIn()
        {
            var oldToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var freshToken = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 7200}}}");
            var (bridge, transport, start) = CreateBridgeHosted(oldToken);
            ConfigureAuthReply(transport, freshToken);
            var http = new ScriptedHttpTransport();
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Rejected\"}");
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Still rejected\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                StandaloneAuth = new FakeStandaloneAuth(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var changed = 0;
            session.Changed += () => changed++;

            var task = session.Backend.GetMeAsync();

            Assert.IsTrue(task.IsFaulted);
            Assert.IsFalse(session.IsHosted);
            Assert.AreEqual(SessionState.NeedsSignIn, session.State);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Hosted_SignOut_DoesNothing()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var (bridge, _, start) = CreateBridgeHosted(token);
            var auth = new FakeStandaloneAuth();

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                StandaloneAuth = auth,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var changed = 0;
            session.Changed += () => changed++;

            session.SignOut();

            Assert.IsTrue(session.IsHosted);
            Assert.AreEqual(SessionState.SignedIn, session.State);
            Assert.AreEqual(0, auth.SignOutCalls);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void Navigate_UrlsFromEnvironmentTable()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 3600}}}");
            var (bridge, _, start) = CreateNavigateHosted(token, "staging");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = new ScriptedHttpTransport(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            Assert.IsTrue(session.IsHosted);
            Assert.AreEqual(GameEnvironment.Staging, session.Environment);
            Assert.AreEqual("https://api.kruchaang.win", session.ApiUrl);
            Assert.AreEqual("https://content.kruchaang.win/staging/", session.ContentUrl);
        }

        [Test]
        public void Navigate_TokenUnder5Minutes_RaisesTokenExpiring()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 240}}}");
            var (bridge, _, start) = CreateNavigateHosted(token, "dev");
            var http = new ScriptedHttpTransport();
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                HttpTransport = http,
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            var expiring = 0;
            session.TokenExpiring += () => expiring++;

            var player = session.Backend.GetMeAsync().Result;

            Assert.AreEqual("p1", player.PlayerId);
            Assert.AreEqual(1, expiring);
        }

        [Test]
        public void Navigate_ReturnForNewToken_NavigatesWithGameFragment()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 240}}}");
            var (bridge, transport, start) = CreateNavigateHosted(token, "dev", "https://dev.kruchaang.win/#games");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GameId = "mytharmy",
                HttpTransport = new ScriptedHttpTransport(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            session.ReturnForNewToken();

            CollectionAssert.AreEqual(new[] { "https://dev.kruchaang.win/#game=mytharmy" }, transport.Navigations);
        }

        [Test]
        public void Navigate_ReturnForNewToken_ReplacesOnlyFragment()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 240}}}");
            var (bridge, transport, start) = CreateNavigateHosted(token, "dev", "https://dev.kruchaang.win/app/?x=1#games");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GameId = "mytharmy",
                HttpTransport = new ScriptedHttpTransport(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            session.ReturnForNewToken();

            CollectionAssert.AreEqual(new[] { "https://dev.kruchaang.win/app/?x=1#game=mytharmy" }, transport.Navigations);
        }

        [Test]
        public void Navigate_ReturnForNewToken_NoFragmentInReturn_AppendsGameFragment()
        {
            var token = JwtExpiryTests.MakeJwt($"{{\"exp\":{NowUnix + 240}}}");
            var (bridge, transport, start) = CreateNavigateHosted(token, "dev", "https://dev.kruchaang.win/app/");

            var session = PlayerSession.CreateAsync(bridge, start, new PlayerSessionOptions
            {
                GameId = "mytharmy",
                HttpTransport = new ScriptedHttpTransport(),
                Delay = new ImmediateDelay(),
                UtcNowUnixSeconds = () => NowUnix
            }).Result;

            session.ReturnForNewToken();

            CollectionAssert.AreEqual(new[] { "https://dev.kruchaang.win/app/#game=mytharmy" }, transport.Navigations);
        }
    }
}
