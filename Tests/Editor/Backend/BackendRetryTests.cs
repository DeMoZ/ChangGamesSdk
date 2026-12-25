using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class BackendRetryTests
    {
        private ScriptedHttpTransport http;
        private StaticTokenSource tokens;
        private ImmediateDelay delay;
        private BackendClient client;

        [SetUp]
        public void SetUp()
        {
            http = new ScriptedHttpTransport();
            tokens = new StaticTokenSource();
            delay = new ImmediateDelay();
            client = new BackendClient("https://dev-api.kruchaang.win", http, tokens, null, delay);
        }

        [Test]
        public void Status429WithRetryAfter_WaitsThatLongThenSucceeds()
        {
            http.Enqueue(429, "{\"code\":\"rate_limited\",\"message\":\"Too many requests\"}", "Retry-After", "2");
            http.Enqueue(200, "{\"playerId\":\"p1\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("p1", task.Result.PlayerId);
            Assert.AreEqual(2, http.Requests.Count);
            CollectionAssert.AreEqual(new[] { 2.0 }, delay.Waits);
        }

        [Test]
        public void Status503_RetriesThreeTimesThenThrows()
        {
            http.Enqueue(503, "{\"code\":\"unavailable\",\"message\":\"Down\"}");
            http.Enqueue(503, "{\"code\":\"unavailable\",\"message\":\"Down\"}");
            http.Enqueue(503, "{\"code\":\"unavailable\",\"message\":\"Down\"}");
            http.Enqueue(503, "{\"code\":\"unavailable\",\"message\":\"Down\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsFaulted);
            var ex = task.Exception.InnerException as BackendException;
            Assert.IsNotNull(ex);
            Assert.AreEqual(503, ex.Status);
            Assert.AreEqual(4, http.Requests.Count);
            CollectionAssert.AreEqual(new[] { 1.0, 2.0, 4.0 }, delay.Waits);
        }

        [Test]
        public void NetworkError_IsRetried()
        {
            http.Enqueue(0, null);
            http.Enqueue(200, "{\"playerId\":\"p2\",\"env\":\"dev\",\"signInProvider\":\"anonymous\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("p2", task.Result.PlayerId);
            Assert.AreEqual(2, http.Requests.Count);
            CollectionAssert.AreEqual(new[] { 1.0 }, delay.Waits);
        }

        [Test]
        public void RetryAfterNotNumber_UsesBackoff()
        {
            http.Enqueue(429, "{\"code\":\"rate_limited\",\"message\":\"Slow down\"}", "Retry-After", "Wed, 21 Oct 2026 07:28:00 GMT");
            http.Enqueue(200, "{\"playerId\":\"p3\",\"env\":\"dev\",\"signInProvider\":\"google.com\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            CollectionAssert.AreEqual(new[] { 1.0 }, delay.Waits);
        }

        [Test]
        public void Status400_NotRetried()
        {
            http.Enqueue(400, "{\"code\":\"bad_request\",\"message\":\"Bad\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsFaulted);
            var ex = task.Exception.InnerException as BackendException;
            Assert.IsNotNull(ex);
            Assert.AreEqual(400, ex.Status);
            Assert.AreEqual(1, http.Requests.Count);
            Assert.AreEqual(0, delay.Waits.Count);
        }

        [Test]
        public void Status404_NotRetried()
        {
            http.Enqueue(404, "{\"code\":\"not_found\",\"message\":\"Missing\"}");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsFaulted);
            var ex = task.Exception.InnerException as BackendException;
            Assert.IsNotNull(ex);
            Assert.AreEqual(404, ex.Status);
            Assert.AreEqual(1, http.Requests.Count);
            Assert.AreEqual(0, delay.Waits.Count);
        }
    }
}
