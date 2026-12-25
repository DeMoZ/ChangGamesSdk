using System.Collections.Generic;
using System.Threading.Tasks;
using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class BackendClientSpikeTests
    {
        private ScriptedHttpTransport http;
        private StaticTokenSource tokens;
        private List<string> logs;

        private BackendClient Create(string apiUrl = "https://dev-api.kruchaang.win")
        {
            http = new ScriptedHttpTransport();
            tokens = new StaticTokenSource();
            logs = new List<string>();
            return new BackendClient(apiUrl, http, tokens, logs.Add, new ImmediateDelay());
        }

        private static BackendException Failure(Task task)
        {
            Assert.AreEqual(TaskStatus.Faulted, task.Status);
            return (BackendException)task.Exception.InnerException;
        }

        [Test]
        public void GetMe_SendsGetWithBearer()
        {
            var client = Create();
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");
            client.GetMeAsync();
            Assert.AreEqual("GET", http.Requests[0].Method);
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me", http.Requests[0].Url);
            Assert.AreEqual("Bearer test-token", http.Requests[0].Headers["Authorization"]);
        }

        [Test]
        public void GetMe_ParsesPlayer()
        {
            var client = Create();
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");
            var player = client.GetMeAsync().Result;
            Assert.AreEqual("p1", player.PlayerId);
            Assert.AreEqual("dev", player.Env);
            Assert.AreEqual("google.com", player.SignInProvider);
        }

        [Test]
        public void GetProgress_PathEscapesLanguage()
        {
            var client = Create();
            http.Enqueue(200, "{}");
            http.Enqueue(200, "{}");
            client.GetProgressAsync("Thai");
            client.GetProgressAsync("a b");
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me/progress/Thai", http.Requests[0].Url);
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me/progress/a%20b", http.Requests[1].Url);
        }

        [Test]
        public void GetProgress_ParsesWordsAndSentences()
        {
            var client = Create();
            http.Enqueue(200,
                "{\"words\":[{\"key\":\"w1\",\"mark\":3,\"successSequence\":2,\"utcTime\":\"2026-01-02T03:04:05Z\"," +
                "\"answers\":[{\"utcTime\":\"2026-01-02T03:04:05Z\",\"isCorrect\":true}]}]," +
                "\"sentences\":[{\"key\":\"s1\",\"mark\":1,\"successSequence\":0,\"utcTime\":\"2026-01-03T00:00:00Z\",\"answers\":[]}]}");
            var logsResult = client.GetProgressAsync("Thai").Result;
            Assert.AreEqual(1, logsResult.Words.Count);
            Assert.AreEqual("w1", logsResult.Words[0].Key);
            Assert.AreEqual(3, logsResult.Words[0].Mark);
            Assert.AreEqual(2, logsResult.Words[0].SuccessSequence);
            Assert.IsTrue(logsResult.Words[0].Answers[0].IsCorrect);
            Assert.AreEqual("s1", logsResult.Sentences[0].Key);
        }

        [Test]
        public void GetProgress_EmptyLists_NotNull()
        {
            var client = Create();
            http.Enqueue(200, "{}");
            var result = client.GetProgressAsync("Thai").Result;
            Assert.IsNotNull(result.Words);
            Assert.IsNotNull(result.Sentences);
            Assert.AreEqual(0, result.Words.Count);
        }

        [Test]
        public void Non2xx_ThrowsWithStatusCodeAndMessage()
        {
            var client = Create();
            http.Enqueue(403, "{\"code\":\"forbidden\",\"message\":\"Not yours.\"}");
            var exception = Failure(client.GetMeAsync());
            Assert.AreEqual(403, exception.Status);
            Assert.AreEqual("forbidden", exception.Code);
            Assert.AreEqual("Not yours.", exception.Message);
            Assert.IsFalse(exception.IsUnauthorized);
        }

        [Test]
        public void Non2xxWithoutJson_ThrowsWithStatus()
        {
            var client = Create();
            http.Enqueue(502, "<html>Bad gateway</html>");
            http.Enqueue(502, "<html>Bad gateway</html>");
            http.Enqueue(502, "<html>Bad gateway</html>");
            http.Enqueue(502, "<html>Bad gateway</html>");
            var exception = Failure(client.GetMeAsync());
            Assert.AreEqual(502, exception.Status);
            Assert.IsNotEmpty(exception.Code);
        }

        [Test]
        public void GetMe_NonJsonBody_ThrowsBackendException()
        {
            var client = Create();
            http.Enqueue(200, "<html>proxy page</html>");
            var exception = Failure(client.GetMeAsync());
            Assert.AreEqual(200, exception.Status);
            Assert.AreEqual("bad-response", exception.Code);
        }

        [Test]
        public void ApiUrlTrailingSlash_NoDoubleSlash()
        {
            var client = Create("https://dev-api.kruchaang.win/");
            http.Enqueue(200, "{}");
            client.GetMeAsync();
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me", http.Requests[0].Url);
        }

        [Test]
        public void Log_HasMethodPathStatusOnly()
        {
            var client = Create();
            http.Enqueue(200, "{\"playerId\":\"secret-player\"}");
            client.GetMeAsync();
            Assert.AreEqual(1, logs.Count);
            Assert.AreEqual("GET /v1/me 200", logs[0]);
        }
    }
}
