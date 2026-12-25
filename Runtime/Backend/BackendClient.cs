using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public sealed class BackendClient
    {
        private const int MaxRetries = 3;
        private static readonly double[] BackoffSeconds = { 1.0, 2.0, 4.0 };
        private static readonly JsonSerializerSettings NoDateParseSettings = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None };

        private readonly string apiUrl;
        private readonly IHttpTransport http;
        private readonly IAccessTokenSource tokens;
        private readonly Action<string> log;
        private readonly IRealtimeDelay delay;

        public BackendClient(
            string apiUrl,
            IHttpTransport http,
            IAccessTokenSource tokens,
            Action<string> log = null,
            IRealtimeDelay delay = null)
        {
            this.apiUrl = apiUrl.TrimEnd('/');
            this.http = http;
            this.tokens = tokens;
            this.log = log;
            this.delay = delay ?? new UnityRealtimeDelay();
        }

        public Task<BackendPlayer> GetMeAsync()
        {
            return SendJsonAsync<BackendPlayer>("GET", "/v1/me", null);
        }

        public async Task<ProgressLogs> GetProgressAsync(string lang)
        {
            var logs = await SendJsonAsync<ProgressLogs>("GET", $"/v1/me/progress/{Uri.EscapeDataString(lang)}", null);
            return NormalizeLogs(logs);
        }

        public async Task<ProgressLogs> PostChangedLogsAsync(
            string lang,
            IReadOnlyList<ProgressLog> words,
            IReadOnlyList<ProgressLog> sentences)
        {
            var payload = new ProgressLogs
            {
                Words = words == null ? new List<ProgressLog>() : new List<ProgressLog>(words),
                Sentences = sentences == null ? new List<ProgressLog>() : new List<ProgressLog>(sentences)
            };
            var body = JsonConvert.SerializeObject(payload);
            var merged = await SendJsonAsync<ProgressLogs>("POST", $"/v1/me/progress/{Uri.EscapeDataString(lang)}", body);
            return NormalizeLogs(merged);
        }

        public async Task<GameSave> GetSaveAsync(string gameId)
        {
            var path = $"/v1/me/games/{Uri.EscapeDataString(gameId)}/save";
            var response = await ExecuteWithPolicyAsync("GET", path, null);
            if (response.Status == 404)
            {
                return new GameSave { Revision = 0, DataJson = null };
            }

            if (response.Status < 200 || response.Status > 299)
            {
                throw CreateException(response);
            }

            if (string.IsNullOrWhiteSpace(response.Body))
            {
                return new GameSave { Revision = 0, DataJson = null };
            }

            var wire = Deserialize<GameSaveWire>(response);
            return ToGameSave(wire);
        }

        public async Task<SaveResult> PutSaveAsync(string gameId, int baseRevision, string dataJson)
        {
            var path = $"/v1/me/games/{Uri.EscapeDataString(gameId)}/save";
            var wireRequest = new PutSaveRequestWire
            {
                BaseRevision = baseRevision,
                Data = dataJson == null ? null : new JRaw(dataJson)
            };
            var body = JsonConvert.SerializeObject(wireRequest);
            var response = await ExecuteWithPolicyAsync("PUT", path, body);
            if (response.Status == 409)
            {
                var conflict = Deserialize<SaveConflictWire>(response);
                var current = ToGameSave(conflict.Current);
                return new SaveResult
                {
                    Status = SaveStatus.Conflict,
                    Revision = current.Revision,
                    Current = current
                };
            }

            if (response.Status < 200 || response.Status > 299)
            {
                throw CreateException(response);
            }

            var saved = Deserialize<PutSaveResponseWire>(response);
            return new SaveResult
            {
                Status = SaveStatus.Saved,
                Revision = saved.Revision
            };
        }

        public async Task<List<string>> GetEntitlementsAsync()
        {
            var wire = await SendJsonAsync<EntitlementsWire>("GET", "/v1/me/entitlements", null);
            return wire.Owned ?? new List<string>();
        }

        private async Task<T> SendJsonAsync<T>(string method, string path, string body) where T : class, new()
        {
            var response = await ExecuteWithPolicyAsync(method, path, body);
            if (response.Status < 200 || response.Status > 299)
            {
                throw CreateException(response);
            }

            if (string.IsNullOrEmpty(response.Body))
            {
                return new T();
            }

            return Deserialize<T>(response);
        }

        private async Task<HttpResponse> ExecuteWithPolicyAsync(string method, string path, string body)
        {
            var refreshed = false;
            var retryAttempt = 0;
            while (true)
            {
                var token = await tokens.GetTokenAsync(false);
                var response = await SendOnceAsync(method, path, body, token);
                if (response.Status == 401)
                {
                    if (!refreshed)
                    {
                        refreshed = true;
                        var newToken = await tokens.GetTokenAsync(true);
                        var retried = await SendOnceAsync(method, path, body, newToken);
                        if (retried.Status == 401)
                        {
                            tokens.ReportUnauthorized();
                            return retried;
                        }

                        response = retried;
                    }
                    else
                    {
                        tokens.ReportUnauthorized();
                        return response;
                    }
                }

                if (IsRetryable(response.Status) && retryAttempt < MaxRetries)
                {
                    var waitSeconds = GetRetryDelaySeconds(response, retryAttempt);
                    retryAttempt++;
                    await delay.DelayAsync(waitSeconds);
                    continue;
                }

                return response;
            }
        }

        private async Task<HttpResponse> SendOnceAsync(string method, string path, string body, string token)
        {
            var request = new HttpRequest { Method = method, Url = $"{apiUrl}{path}", Body = body };
            request.Headers["Authorization"] = $"Bearer {token}";
            request.Headers["Accept"] = "application/json";
            if (body != null)
            {
                request.Headers["Content-Type"] = "application/json";
            }

            var response = await http.SendAsync(request);
            log?.Invoke($"{method} {path} {response.Status}");
            return response;
        }

        private static bool IsRetryable(int status)
        {
            return status == 0 || status == 429 || (status >= 500 && status <= 599);
        }

        private static double GetRetryDelaySeconds(HttpResponse response, int retryAttempt)
        {
            if (response.Headers != null
                && response.Headers.TryGetValue("Retry-After", out var raw)
                && !string.IsNullOrWhiteSpace(raw)
                && double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                && parsed >= 0.0)
            {
                return parsed;
            }

            return BackoffSeconds[retryAttempt];
        }

        private static T Deserialize<T>(HttpResponse response) where T : class, new()
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(response.Body, NoDateParseSettings) ?? new T();
            }
            catch (JsonException)
            {
                throw new BackendException(response.Status, "bad-response", "The response is not valid JSON.");
            }
        }

        private static ProgressLogs NormalizeLogs(ProgressLogs logs)
        {
            if (logs.Words == null)
            {
                logs.Words = new List<ProgressLog>();
            }

            if (logs.Sentences == null)
            {
                logs.Sentences = new List<ProgressLog>();
            }

            return logs;
        }

        private static GameSave ToGameSave(GameSaveWire wire)
        {
            if (wire == null)
            {
                return new GameSave { Revision = 0, DataJson = null };
            }

            string raw = null;
            if (wire.Data != null && wire.Data.Value != null)
            {
                var text = wire.Data.Value.ToString();
                if (!string.Equals(text, "null", StringComparison.Ordinal))
                {
                    raw = text;
                }
            }

            return new GameSave
            {
                Revision = wire.Revision,
                DataJson = raw
            };
        }

        private static BackendException CreateException(HttpResponse response)
        {
            var code = $"http-{response.Status}";
            var message = $"HTTP {response.Status}";
            var token = ProtocolCodec.ParseToken(response.Body);
            if (token is JObject error)
            {
                if (error["code"] is JValue codeValue && codeValue.Type == JTokenType.String)
                {
                    code = (string)codeValue;
                }

                if (error["message"] is JValue messageValue && messageValue.Type == JTokenType.String)
                {
                    message = (string)messageValue;
                }
            }

            return new BackendException(response.Status, code, message);
        }
    }
}
