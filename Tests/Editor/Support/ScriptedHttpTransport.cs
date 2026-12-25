using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KruChaang.Games.Tests
{
    public sealed class ScriptedHttpTransport : IHttpTransport
    {
        public Queue<HttpResponse> Responses { get; } = new Queue<HttpResponse>();
        public List<HttpRequest> Requests { get; } = new List<HttpRequest>();

        public void Enqueue(int status, string body = null, params string[] headerPairs)
        {
            var response = new HttpResponse { Status = status, Body = body };
            for (var i = 0; i + 1 < headerPairs.Length; i += 2)
            {
                response.Headers[headerPairs[i]] = headerPairs[i + 1];
            }

            Responses.Enqueue(response);
        }

        public Task<HttpResponse> SendAsync(HttpRequest request)
        {
            Requests.Add(request);
            if (Responses.Count == 0)
            {
                throw new InvalidOperationException("No scripted response left.");
            }

            return Task.FromResult(Responses.Dequeue());
        }
    }

    public sealed class StaticTokenSource : IAccessTokenSource
    {
        public string Token { get; set; } = "test-token";
        public string RefreshedToken { get; set; } = "refreshed-token";
        public int ForcedRefreshes { get; private set; }
        public int UnauthorizedReports { get; private set; }

        public Task<string> GetTokenAsync(bool forceRefresh)
        {
            if (forceRefresh)
            {
                ForcedRefreshes++;
                Token = RefreshedToken;
            }

            return Task.FromResult(Token);
        }

        public void ReportUnauthorized()
        {
            UnauthorizedReports++;
        }
    }
}
