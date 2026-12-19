using System.Collections.Generic;
using KruChaang.Games.Testing;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class BackendDataTests
    {
        private ScriptedHttpTransport http;
        private StaticTokenSource tokens;
        private BackendClient client;

        [SetUp]
        public void SetUp()
        {
            http = new ScriptedHttpTransport();
            tokens = new StaticTokenSource();
            client = new BackendClient("https://dev-api.kruchaang.win", http, tokens, null, new ImmediateDelay());
        }

        [Test]
        public void PostChangedLogs_BodyHasOnlyGivenLogs()
        {
            http.Enqueue(200, "{\"words\":[{\"key\":\"w1\",\"mark\":2,\"successSequence\":1,\"utcTime\":\"2026-01-02T03:04:05.678Z\",\"answers\":[]}],\"sentences\":[]}");
            var words = new List<ProgressLog>
            {
                new ProgressLog
                {
                    Key = "w1",
                    Mark = 2,
                    SuccessSequence = 1,
                    UtcTime = "2026-01-02T03:04:05.678Z",
                    Answers = new List<LogAnswer> { new LogAnswer { UtcTime = "2026-01-02T03:04:05.678Z", IsCorrect = true } }
                }
            };

            var task = client.PostChangedLogsAsync("Thai", words, null);

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("POST", http.Requests[0].Method);
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me/progress/Thai", http.Requests[0].Url);
            var body = JObject.Parse(http.Requests[0].Body);
            Assert.AreEqual(1, ((JArray)body["words"]).Count);
            Assert.AreEqual("w1", (string)body["words"][0]["key"]);
            Assert.AreEqual(0, ((JArray)body["sentences"]).Count);
        }

        [Test]
        public void PostChangedLogs_ReturnsMergedLogs()
        {
            http.Enqueue(200, "{\"words\":[{\"key\":\"w1\",\"mark\":5,\"successSequence\":3,\"utcTime\":\"2026-01-02T03:04:05.678Z\",\"answers\":[{\"utcTime\":\"2026-01-02T03:04:05.678Z\",\"isCorrect\":true}]}],\"sentences\":[{\"key\":\"s1\",\"mark\":1,\"successSequence\":0,\"utcTime\":\"2026-01-02T03:04:05.678Z\",\"answers\":[]}]}");

            var task = client.PostChangedLogsAsync("Thai", new List<ProgressLog>(), new List<ProgressLog>());

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(1, task.Result.Words.Count);
            Assert.AreEqual(5, task.Result.Words[0].Mark);
            Assert.AreEqual(1, task.Result.Sentences.Count);
            Assert.AreEqual("s1", task.Result.Sentences[0].Key);
        }

        [Test]
        public void GetSave_404_ReturnsRevisionZeroNullData()
        {
            http.Enqueue(404, "{\"code\":\"not_found\",\"message\":\"No save\"}");

            var task = client.GetSaveAsync("mytharmy");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(0, task.Result.Revision);
            Assert.IsNull(task.Result.DataJson);
        }

        [Test]
        public void GetSave_EmptyBody_ReturnsRevisionZero()
        {
            http.Enqueue(200, "");

            var task = client.GetSaveAsync("mytharmy");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(0, task.Result.Revision);
            Assert.IsNull(task.Result.DataJson);
        }

        [Test]
        public void GetSave_ReturnsRawDataUnchanged()
        {
            var rawData = "{\"wave\":3,\"extra\":[1,2],\"flag\":true}";
            http.Enqueue(200, $"{{\"revision\":4,\"data\":{rawData}}}");

            var task = client.GetSaveAsync("mytharmy");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(4, task.Result.Revision);
            Assert.AreEqual(rawData, task.Result.DataJson);
        }

        [Test]
        public void GetSave_PreservesIso8601TimestampsVerbatim()
        {
            var rawData = "{\"savedAt\":\"2026-01-02T03:04:05.000Z\",\"localAt\":\"2026-01-02T05:04:05.000+02:00\"}";
            http.Enqueue(200, $"{{\"revision\":5,\"data\":{rawData}}}");

            var task = client.GetSaveAsync("mytharmy");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(5, task.Result.Revision);
            Assert.AreEqual(rawData, task.Result.DataJson);
        }

        [Test]
        public void PutSave_SendsBaseRevisionAndRawData()
        {
            var rawData = "{\"wave\": 3,  \"units\": [\"a\"]}";
            http.Enqueue(200, "{\"revision\":1}");

            var task = client.PutSaveAsync("mytharmy", 0, rawData);

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("PUT", http.Requests[0].Method);
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me/games/mytharmy/save", http.Requests[0].Url);
            StringAssert.Contains($"\"data\":{rawData}", http.Requests[0].Body);
            StringAssert.Contains("\"baseRevision\":0", http.Requests[0].Body);
        }

        [Test]
        public void PutSave_Ok_ReturnsSavedWithNewRevision()
        {
            http.Enqueue(200, "{\"revision\":7}");

            var task = client.PutSaveAsync("mytharmy", 6, "{\"wave\":7}");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(SaveStatus.Saved, task.Result.Status);
            Assert.IsFalse(task.Result.IsConflict);
            Assert.AreEqual(7, task.Result.Revision);
        }

        [Test]
        public void PutSave_409_ReturnsConflictWithCurrent()
        {
            var currentData = "{\"wave\":9}";
            http.Enqueue(409, $"{{\"code\":\"revision_conflict\",\"message\":\"Stale\",\"current\":{{\"revision\":8,\"data\":{currentData}}}}}");

            var task = client.PutSaveAsync("mytharmy", 6, "{\"wave\":7}");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual(SaveStatus.Conflict, task.Result.Status);
            Assert.IsTrue(task.Result.IsConflict);
            Assert.AreEqual(8, task.Result.Revision);
            Assert.IsNotNull(task.Result.Current);
            Assert.AreEqual(8, task.Result.Current.Revision);
            Assert.AreEqual(currentData, task.Result.Current.DataJson);
        }

        [Test]
        public void PutSave_413_ThrowsWithCodeTooLarge()
        {
            http.Enqueue(413, "{\"code\":\"too_large\",\"message\":\"Save exceeds 256 KB\"}");

            var task = client.PutSaveAsync("mytharmy", 0, "{}");

            Assert.IsTrue(task.IsFaulted);
            var ex = task.Exception.InnerException as BackendException;
            Assert.IsNotNull(ex);
            Assert.AreEqual(413, ex.Status);
            Assert.AreEqual("too_large", ex.Code);
        }

        [Test]
        public void PutSave_GameIdEscapedInPath()
        {
            http.Enqueue(200, "{\"revision\":1}");

            var task = client.PutSaveAsync("myth army/1", 0, "{}");

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.AreEqual("https://dev-api.kruchaang.win/v1/me/games/myth%20army%2F1/save", http.Requests[0].Url);
        }

        [Test]
        public void GetEntitlements_ReturnsOwnedIds()
        {
            http.Enqueue(200, "{\"owned\":[\"mytharmy.full\",\"mytharmy.skin\"]}");

            var task = client.GetEntitlementsAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            CollectionAssert.AreEqual(new[] { "mytharmy.full", "mytharmy.skin" }, task.Result);
        }

        [Test]
        public void GetEntitlements_EmptyOwned_EmptyList()
        {
            http.Enqueue(200, "{\"owned\":[]}");

            var task = client.GetEntitlementsAsync();

            Assert.IsTrue(task.IsCompletedSuccessfully);
            Assert.IsNotNull(task.Result);
            Assert.AreEqual(0, task.Result.Count);
        }
    }
}
