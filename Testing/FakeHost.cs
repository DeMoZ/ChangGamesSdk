using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KruChaang.Games.Testing
{
    public sealed class FakeHost : IHostTransport
    {
        private sealed class Runner : MonoBehaviour
        {
            public FakeHost Host;

            private void Update()
            {
                Host?.Flush();
            }
        }

        private readonly Queue<InboundMessage> queue = new Queue<InboundMessage>();
        private FakeBackend backend;

        public HostChannel Channel { get; set; } = HostChannel.Window;
        public string Origin { get; set; } = "https://dev.kruchaang.win";
        public string Hostname { get; set; } = "dev-game.kruchaang.win";
        public LaunchInfo Launch { get; set; }
        public bool Silent { get; set; }
        public string NextToken { get; set; }
        public Dictionary<string, PurchaseResult> PurchaseResults { get; } = new Dictionary<string, PurchaseResult>(StringComparer.Ordinal);
        public PurchaseResult DefaultPurchaseResult { get; set; } = PurchaseResult.Success;

        public FakeBackend Backend
        {
            get => backend;
            set
            {
                backend = value;
                SyncLaunchTokenToBackend();
            }
        }

        public List<string> ReceivedTypes { get; } = new List<string>();
        public List<string> Exits { get; } = new List<string>();
        public List<string> PurchaseRequests { get; } = new List<string>();
        public int SignInRequests { get; private set; }
        public List<string> Navigations { get; } = new List<string>();

        public event Action<InboundMessage> Received;

        public FakeHost()
        {
            var token = CreateFakeJwt(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600);
            Launch = BuildLaunchInfo(token, GameEnvironment.Dev, false, "en", "th");
        }

        public static LaunchInfo BuildLaunchInfo(
            string token,
            GameEnvironment env = GameEnvironment.Dev,
            bool isGuest = false,
            string uiLang = "en",
            string learnLang = "th",
            SafeArea safeArea = default,
            bool muted = false)
        {
            var payload = new JObject
            {
                ["token"] = token,
                ["env"] = EnvironmentTable.ToWireName(env),
                ["apiUrl"] = EnvironmentTable.ApiUrl(env),
                ["contentUrl"] = EnvironmentTable.ContentUrl(env),
                ["uiLang"] = uiLang,
                ["learnLang"] = learnLang,
                ["platform"] = "webgl",
                ["safeArea"] = new JObject
                {
                    ["top"] = safeArea.Top,
                    ["right"] = safeArea.Right,
                    ["bottom"] = safeArea.Bottom,
                    ["left"] = safeArea.Left
                },
                ["muted"] = muted,
                ["isGuest"] = isGuest
            };
            LaunchInfo.TryParse(payload, out var info);
            return info;
        }

        public static string CreateFakeJwt(long expUnixSeconds, string sub = "fake-player-1")
        {
            var header = Base64Url("{\"alg\":\"RS256\",\"typ\":\"JWT\"}");
            var body = Base64Url($"{{\"sub\":\"{sub}\",\"exp\":{expUnixSeconds}}}");
            return $"{header}.{body}.fake-sig";
        }

        public void Send(string json, string targetOrigin)
        {
            if (Channel == HostChannel.Window && !string.Equals(targetOrigin, Origin, StringComparison.Ordinal))
            {
                return;
            }

            var envelope = ProtocolCodec.Parse(json);
            if (envelope == null)
            {
                return;
            }

            ReceivedTypes.Add(envelope.Type);
            switch (envelope.Type)
            {
                case MessageTypes.Ready:
                    if (!Silent && Launch != null)
                    {
                        SyncLaunchTokenToBackend();
                        QueueEnvelope(MessageTypes.Launch, null, BuildLaunchPayload(Launch));
                    }

                    break;
                case MessageTypes.AuthRefresh:
                    var token = !string.IsNullOrEmpty(NextToken) ? NextToken : Launch?.Token ?? string.Empty;
                    if (backend != null && !string.IsNullOrEmpty(token))
                    {
                        backend.RegisterToken(token);
                    }

                    QueueEnvelope(MessageTypes.AuthToken, envelope.Id, new JObject { ["token"] = token });
                    break;
                case MessageTypes.PurchaseRequest:
                    var productId = (envelope.Payload["productId"] as JValue)?.Value as string ?? string.Empty;
                    PurchaseRequests.Add(productId);
                    var result = PurchaseResults.TryGetValue(productId, out var configured)
                        ? configured
                        : DefaultPurchaseResult;
                    if (result == PurchaseResult.Success && backend != null && !string.IsNullOrEmpty(productId))
                    {
                        backend.Grant(productId);
                    }

                    QueueEnvelope(MessageTypes.PurchaseResult, envelope.Id, new JObject { ["result"] = PurchaseResultWire.ToWire(result) });
                    break;
                case MessageTypes.Exit:
                    var reason = (envelope.Payload["reason"] as JValue)?.Value as string ?? string.Empty;
                    Exits.Add(reason);
                    break;
                case MessageTypes.SignInRequest:
                    SignInRequests++;
                    break;
            }
        }

        public void Navigate(string url)
        {
            Navigations.Add(url);
        }

        public void Pause()
        {
            QueueEnvelope(MessageTypes.Pause, null, new JObject());
        }

        public void Resume()
        {
            QueueEnvelope(MessageTypes.Resume, null, new JObject());
        }

        public void Back()
        {
            QueueEnvelope(MessageTypes.Back, null, new JObject());
        }

        public void Send(string rawJson)
        {
            queue.Enqueue(new InboundMessage(rawJson, Origin, true, Channel));
        }

        public void Flush()
        {
            var count = queue.Count;
            for (var i = 0; i < count; i++)
            {
                var message = queue.Dequeue();
                Received?.Invoke(message);
            }
        }

        public GameObject Install()
        {
            var go = new GameObject("KruChaangFakeHostRunner") { hideFlags = HideFlags.HideInHierarchy };
            if (Application.isPlaying)
            {
                UnityEngine.Object.DontDestroyOnLoad(go);
            }

            var runner = go.AddComponent<Runner>();
            runner.Host = this;
            return go;
        }

        private void QueueEnvelope(string type, string id, JObject payload)
        {
            Send(ProtocolCodec.Serialize(type, id, payload));
        }

        private void SyncLaunchTokenToBackend()
        {
            if (backend != null && Launch != null && !string.IsNullOrEmpty(Launch.Token))
            {
                backend.RegisterToken(Launch.Token, env: EnvironmentTable.ToWireName(Launch.Environment));
            }
        }

        private static JObject BuildLaunchPayload(LaunchInfo info)
        {
            var payload = new JObject
            {
                ["token"] = info.Token,
                ["env"] = EnvironmentTable.ToWireName(info.Environment),
                ["apiUrl"] = info.ApiUrl,
                ["contentUrl"] = info.ContentUrl,
                ["platform"] = info.Platform ?? "webgl",
                ["safeArea"] = new JObject
                {
                    ["top"] = info.SafeArea.Top,
                    ["right"] = info.SafeArea.Right,
                    ["bottom"] = info.SafeArea.Bottom,
                    ["left"] = info.SafeArea.Left
                },
                ["muted"] = info.Muted,
                ["isGuest"] = info.IsGuest
            };
            if (!string.IsNullOrEmpty(info.UiLanguage))
            {
                payload["uiLang"] = info.UiLanguage;
            }

            if (!string.IsNullOrEmpty(info.LearnLanguage))
            {
                payload["learnLang"] = info.LearnLanguage;
            }

            return payload;
        }

        private static string Base64Url(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
