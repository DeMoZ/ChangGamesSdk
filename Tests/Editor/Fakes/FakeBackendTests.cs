using System.Collections.Generic;
using KruChaang.Games.Testing;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class FakeBackendTests
    {
        private const string ApiUrl = "https://dev-api.kruchaang.win";

        private static BackendClient CreateClient(FakeBackend backend, string token = "valid-token", ImmediateDelay delay = null)
        {
            var tokens = new StaticTokenSource { Token = token, RefreshedToken = token };
            return new BackendClient(ApiUrl, backend, tokens, null, delay ?? new ImmediateDelay());
        }

        [Test]
        public void Me_WithToken_ReturnsPlayer()
        {
            var backend = new FakeBackend("valid-token", "player-42", "dev", "google.com");
            var client = CreateClient(backend);

            var player = client.GetMeAsync().Result;

            Assert.AreEqual("player-42", player.PlayerId);
            Assert.AreEqual("dev", player.Env);
            Assert.AreEqual("google.com", player.SignInProvider);
        }

        [Test]
        public void NoToken_Returns401()
        {
            var backend = new FakeBackend("valid-token");
            var response = backend.SendAsync(new HttpRequest { Method = "GET", Url = $"{ApiUrl}/v1/me" }).Result;

            Assert.AreEqual(401, response.Status);
        }

        [Test]
        public void WrongToken_Returns401()
        {
            var backend = new FakeBackend("valid-token");
            var client = CreateClient(backend, "wrong-token");

            var task = client.GetMeAsync();

            Assert.IsTrue(task.IsFaulted);
            var ex = task.Exception.InnerException as BackendException;
            Assert.IsNotNull(ex);
            Assert.IsTrue(ex.IsUnauthorized);
        }

        [Test]
        public void Progress_PostThenGet_ReturnsLogs()
        {
            var backend = new FakeBackend("valid-token");
            var client = CreateClient(backend);
            var words = new List<ProgressLog>
            {
                new ProgressLog
                {
                    Key = "w1",
                    Mark = 3,
                    SuccessSequence = 2,
                    UtcTime = "2026-01-01T00:00:00.000Z",
                    Answers = new List<LogAnswer> { new LogAnswer { UtcTime = "2026-01-01T00:00:00.000Z", IsCorrect = true } }
                }
            };

            var merged = client.PostChangedLogsAsync("Thai", words, null).Result;
            var all = client.GetProgressAsync("Thai").Result;

            Assert.AreEqual(1, merged.Words.Count);
            Assert.AreEqual("w1", merged.Words[0].Key);
            Assert.AreEqual(1, all.Words.Count);
            Assert.AreEqual(3, all.Words[0].Mark);
        }

        [Test]
        public void Save_FirstWrite_RevisionOne()
        {
            var backend = new FakeBackend("valid-token");
            var client = CreateClient(backend);

            var initial = client.GetSaveAsync("mytharmy").Result;
            Assert.AreEqual(0, initial.Revision);
            Assert.IsNull(initial.DataJson);

            var put = client.PutSaveAsync("mytharmy", 0, "{\"wave\":1}").Result;
            Assert.AreEqual(SaveStatus.Saved, put.Status);
            Assert.AreEqual(1, put.Revision);

            var loaded = client.GetSaveAsync("mytharmy").Result;
            Assert.AreEqual(1, loaded.Revision);
            Assert.AreEqual("{\"wave\":1}", loaded.DataJson);
        }

        [Test]
        public void Save_PreservesIso8601TimestampsVerbatim()
        {
            var backend = new FakeBackend("valid-token");
            var client = CreateClient(backend);
            var rawData = "{\"savedAt\":\"2026-01-02T03:04:05.000Z\",\"localAt\":\"2026-01-02T05:04:05.000+02:00\"}";

            var put = client.PutSaveAsync("mytharmy", 0, rawData).Result;
            Assert.AreEqual(SaveStatus.Saved, put.Status);

            var loaded = client.GetSaveAsync("mytharmy").Result;
            Assert.AreEqual(1, loaded.Revision);
            Assert.AreEqual(rawData, loaded.DataJson);
        }

        [Test]
        public void Save_StaleRevision_Returns409WithCurrent()
        {
            var backend = new FakeBackend("valid-token");
            var client = CreateClient(backend);

            var first = client.PutSaveAsync("mytharmy", 0, "{\"wave\":1}").Result;
            Assert.AreEqual(1, first.Revision);

            var conflict = client.PutSaveAsync("mytharmy", 0, "{\"wave\":2}").Result;
            Assert.AreEqual(SaveStatus.Conflict, conflict.Status);
            Assert.IsTrue(conflict.IsConflict);
            Assert.AreEqual(1, conflict.Current.Revision);
            Assert.AreEqual("{\"wave\":1}", conflict.Current.DataJson);
        }

        [Test]
        public void Entitlements_GrantThenRevoke()
        {
            var backend = new FakeBackend("valid-token");
            var client = CreateClient(backend);

            backend.Grant("mytharmy.full");
            CollectionAssert.AreEqual(new[] { "mytharmy.full" }, client.GetEntitlementsAsync().Result);

            backend.Revoke("mytharmy.full");
            Assert.AreEqual(0, client.GetEntitlementsAsync().Result.Count);
        }

        [Test]
        public void FailNext_ReturnsStatusOnce()
        {
            var backend = new FakeBackend("valid-token");
            var delay = new ImmediateDelay();
            var client = CreateClient(backend, delay: delay);
            backend.FailNext(429, "3");

            var player = client.GetMeAsync().Result;

            Assert.AreEqual("fake-player-1", player.PlayerId);
            CollectionAssert.AreEqual(new[] { 3.0 }, delay.Waits);
        }
    }
}
