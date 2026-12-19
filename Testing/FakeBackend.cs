using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games.Testing
{
    public sealed class FakeBackend : IHttpTransport
    {
        private sealed class PlayerStore
        {
            public Dictionary<string, Dictionary<string, ProgressLog>> WordLogs { get; } = new Dictionary<string, Dictionary<string, ProgressLog>>(StringComparer.Ordinal);
            public Dictionary<string, Dictionary<string, ProgressLog>> SentenceLogs { get; } = new Dictionary<string, Dictionary<string, ProgressLog>>(StringComparer.Ordinal);
            public Dictionary<string, GameSave> Saves { get; } = new Dictionary<string, GameSave>(StringComparer.Ordinal);
            public HashSet<string> Owned { get; } = new HashSet<string>(StringComparer.Ordinal);
        }

        private static readonly JsonSerializerSettings NoDateParseSettings = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None };
        private readonly Dictionary<string, BackendPlayer> tokens = new Dictionary<string, BackendPlayer>(StringComparer.Ordinal);
        private readonly Dictionary<string, PlayerStore> stores = new Dictionary<string, PlayerStore>(StringComparer.Ordinal);
        private readonly Queue<HttpResponse> nextFailures = new Queue<HttpResponse>();

        public string DefaultPlayerId { get; set; } = "fake-player-1";

        public FakeBackend(string expectedToken = null, string playerId = "fake-player-1", string env = "dev", string signInProvider = "google.com")
        {
            DefaultPlayerId = playerId;
            if (!string.IsNullOrEmpty(expectedToken))
            {
                RegisterToken(expectedToken, playerId, env, signInProvider);
            }
        }

        public void RegisterToken(string token, string playerId = null, string env = "dev", string signInProvider = "google.com")
        {
            var id = string.IsNullOrEmpty(playerId) ? DefaultPlayerId : playerId;
            tokens[token] = new BackendPlayer
            {
                PlayerId = id,
                Env = env,
                SignInProvider = signInProvider
            };
            GetStore(id);
        }

        public void Grant(string productId, string playerId = null)
        {
            GetStore(string.IsNullOrEmpty(playerId) ? DefaultPlayerId : playerId).Owned.Add(productId);
        }

        public void Revoke(string productId, string playerId = null)
        {
            GetStore(string.IsNullOrEmpty(playerId) ? DefaultPlayerId : playerId).Owned.Remove(productId);
        }

        public void FailNext(int status, string retryAfter = null)
        {
            var response = new HttpResponse
            {
                Status = status,
                Body = JsonConvert.SerializeObject(new { code = $"http-{status}", message = $"Simulated HTTP {status}" })
            };
            if (!string.IsNullOrEmpty(retryAfter))
            {
                response.Headers["Retry-After"] = retryAfter;
            }

            nextFailures.Enqueue(response);
        }

        public Task<HttpResponse> SendAsync(HttpRequest request)
        {
            if (nextFailures.Count > 0)
            {
                return Task.FromResult(nextFailures.Dequeue());
            }

            if (!TryAuthenticate(request, out var player))
            {
                return Task.FromResult(JsonResponse(401, new { code = "unauthorized", message = "Missing or invalid token" }));
            }

            var path = new Uri(request.Url).AbsolutePath;
            var store = GetStore(player.PlayerId);

            if (path == "/v1/me" && request.Method == "GET")
            {
                return Task.FromResult(JsonResponse(200, player));
            }

            if (path == "/v1/me/entitlements" && request.Method == "GET")
            {
                var owned = store.Owned.OrderBy(id => id, StringComparer.Ordinal).ToList();
                return Task.FromResult(JsonResponse(200, new { owned }));
            }

            const string progressPrefix = "/v1/me/progress/";
            if (path.StartsWith(progressPrefix, StringComparison.Ordinal))
            {
                var lang = Uri.UnescapeDataString(path.Substring(progressPrefix.Length));
                return Task.FromResult(HandleProgress(request, store, lang));
            }

            const string gamesPrefix = "/v1/me/games/";
            const string saveSuffix = "/save";
            if (path.StartsWith(gamesPrefix, StringComparison.Ordinal) && path.EndsWith(saveSuffix, StringComparison.Ordinal))
            {
                var gameId = Uri.UnescapeDataString(path.Substring(gamesPrefix.Length, path.Length - gamesPrefix.Length - saveSuffix.Length));
                return Task.FromResult(HandleSave(request, store, gameId));
            }

            return Task.FromResult(JsonResponse(404, new { code = "not_found", message = $"Unknown path: {path}" }));
        }

        private HttpResponse HandleProgress(HttpRequest request, PlayerStore store, string lang)
        {
            var words = GetLangMap(store.WordLogs, lang);
            var sentences = GetLangMap(store.SentenceLogs, lang);

            if (request.Method == "GET")
            {
                return JsonResponse(200, new ProgressLogs
                {
                    Words = words.Values.ToList(),
                    Sentences = sentences.Values.ToList()
                });
            }

            if (request.Method == "POST")
            {
                var incoming = JsonConvert.DeserializeObject<ProgressLogs>(request.Body, NoDateParseSettings) ?? new ProgressLogs();
                var returned = new ProgressLogs();
                if (incoming.Words != null)
                {
                    foreach (var log in incoming.Words)
                    {
                        words[log.Key] = log;
                        returned.Words.Add(log);
                    }
                }

                if (incoming.Sentences != null)
                {
                    foreach (var log in incoming.Sentences)
                    {
                        sentences[log.Key] = log;
                        returned.Sentences.Add(log);
                    }
                }

                return JsonResponse(200, returned);
            }

            return JsonResponse(405, new { code = "method_not_allowed", message = "Method not allowed" });
        }

        private HttpResponse HandleSave(HttpRequest request, PlayerStore store, string gameId)
        {
            store.Saves.TryGetValue(gameId, out var current);

            if (request.Method == "GET")
            {
                if (current == null)
                {
                    return new HttpResponse { Status = 200, Body = "{\"revision\":0,\"data\":null}" };
                }

                var dataText = current.DataJson ?? "null";
                return new HttpResponse { Status = 200, Body = $"{{\"revision\":{current.Revision},\"data\":{dataText}}}" };
            }

            if (request.Method == "PUT")
            {
                JObject body;
                using (var reader = new JsonTextReader(new StringReader(request.Body)) { DateParseHandling = DateParseHandling.None })
                {
                    body = JObject.Load(reader);
                }

                var baseRevision = (int)body["baseRevision"];
                var currentRevision = current?.Revision ?? 0;
                if (baseRevision != currentRevision)
                {
                    var curData = current?.DataJson ?? "null";
                    return new HttpResponse
                    {
                        Status = 409,
                        Body = $"{{\"code\":\"revision_conflict\",\"message\":\"Save revision conflict\",\"current\":{{\"revision\":{currentRevision},\"data\":{curData}}}}}"
                    };
                }

                var nextRevision = currentRevision + 1;
                var dataToken = body["data"];
                var rawData = dataToken == null || dataToken.Type == JTokenType.Null
                    ? null
                    : dataToken.ToString(Formatting.None);
                store.Saves[gameId] = new GameSave { Revision = nextRevision, DataJson = rawData };
                return new HttpResponse { Status = 200, Body = $"{{\"revision\":{nextRevision}}}" };
            }

            return JsonResponse(405, new { code = "method_not_allowed", message = "Method not allowed" });
        }

        private bool TryAuthenticate(HttpRequest request, out BackendPlayer player)
        {
            player = null;
            if (request.Headers == null || !request.Headers.TryGetValue("Authorization", out var header))
            {
                return false;
            }

            const string prefix = "Bearer ";
            if (string.IsNullOrEmpty(header) || !header.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            var token = header.Substring(prefix.Length);
            return tokens.TryGetValue(token, out player);
        }

        private PlayerStore GetStore(string playerId)
        {
            if (!stores.TryGetValue(playerId, out var store))
            {
                store = new PlayerStore();
                stores[playerId] = store;
            }

            return store;
        }

        private static Dictionary<string, ProgressLog> GetLangMap(
            Dictionary<string, Dictionary<string, ProgressLog>> byLang,
            string lang)
        {
            if (!byLang.TryGetValue(lang, out var map))
            {
                map = new Dictionary<string, ProgressLog>(StringComparer.Ordinal);
                byLang[lang] = map;
            }

            return map;
        }

        private static HttpResponse JsonResponse(int status, object payload)
        {
            return new HttpResponse
            {
                Status = status,
                Body = JsonConvert.SerializeObject(payload)
            };
        }
    }
}
