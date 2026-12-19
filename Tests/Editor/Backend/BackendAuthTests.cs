using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class BackendAuthTests
    {
        [Test]
        public void Status401_RefreshesOnceAndRetriesWithNewToken()
        {
            var http = new ScriptedHttpTransport();
            var tokens = new StaticTokenSource { Token = "old-tok", RefreshedToken = "new-tok" };
            var client = new BackendClient("https://dev-api.kruchaang.win", http, tokens, null, new ImmediateDelay());
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("p1", task.Result.PlayerId);
            Assert.AreEqual(1, tokens.ForcedRefreshes);
            Assert.AreEqual(0, tokens.UnauthorizedReports);
            Assert.AreEqual(2, http.Requests.Count);
            Assert.AreEqual("Bearer old-tok", http.Requests[0].Headers["Authorization"]);
            Assert.AreEqual("Bearer new-tok", http.Requests[1].Headers["Authorization"]);
        }

        [Test]
        public void Status401Twice_ThrowsUnauthorizedAndReportsOnce()
        {
            var http = new ScriptedHttpTransport();
            var tokens = new StaticTokenSource { Token = "old-tok", RefreshedToken = "bad-tok" };
            var client = new BackendClient("https://dev-api.kruchaang.win", http, tokens, null, new ImmediateDelay());
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Expired\"}");
            http.Enqueue(401, "{\"code\":\"unauthorized\",\"message\":\"Still invalid\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsFaulted);
            var ex = task.Exception.InnerException as BackendException;
            Assert.IsNotNull(ex);
            Assert.IsTrue(ex.IsUnauthorized);
            Assert.AreEqual(401, ex.Status);
            Assert.AreEqual(1, tokens.ForcedRefreshes);
            Assert.AreEqual(1, tokens.UnauthorizedReports);
            Assert.AreEqual(2, http.Requests.Count);
        }
    }
}
