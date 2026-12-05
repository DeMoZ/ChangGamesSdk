using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public sealed class BackendClient
    {
        private readonly string apiUrl;
        private readonly IHttpTransport http;
        private readonly IAccessTokenSource tokens;
        private readonly Action<string> log;

        public BackendClient(string apiUrl, IHttpTransport http, IAccessTokenSource tokens, Action<string> log = null)
        {
            this.apiUrl = apiUrl.TrimEnd('/');
            this.http = http;
            this.tokens = tokens;
            this.log = log;
        }

        public Task<BackendPlayer> GetMeAsync()
        {
            return SendAsync<BackendPlayer>("GET", "/v1/me", null);
        }

        public async Task<ProgressLogs> GetProgressAsync(string lang)
        {
            var logs = await SendAsync<ProgressLogs>("GET", $"/v1/me/progress/{Uri.EscapeDataString(lang)}", null);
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

        private async Task<T> SendAsync<T>(string method, string path, string body) where T : class, new()
        {
            var token = await tokens.GetTokenAsync(false);
            var request = new HttpRequest { Method = method, Url = $"{apiUrl}{path}", Body = body };
            request.Headers["Authorization"] = $"Bearer {token}";
            request.Headers["Accept"] = "application/json";
            if (body != null)
            {
                request.Headers["Content-Type"] = "application/json";
            }

            var response = await http.SendAsync(request);
            log?.Invoke($"{method} {path} {response.Status}");
            if (response.Status < 200 || response.Status > 299)
            {
                throw CreateException(response);
            }

            if (string.IsNullOrEmpty(response.Body))
            {
                return new T();
            }

            try
            {
                return JsonConvert.DeserializeObject<T>(response.Body) ?? new T();
            }
            catch (JsonException)
            {
                throw new BackendException(response.Status, "bad-response", "The response is not valid JSON.");
            }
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
