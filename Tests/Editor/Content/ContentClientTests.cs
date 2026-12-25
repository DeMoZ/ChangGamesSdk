using System;
using System.IO;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ContentClientTests
    {
        private const string BaseUrl = "https://content.kruchaang.win/dev/";
        private ScriptedHttpTransport http;
        private FakeAudioClipLoader audio;
        private ContentClient client;
        private string fixtureJson;

        [SetUp]
        public void SetUp()
        {
            http = new ScriptedHttpTransport();
            audio = new FakeAudioClipLoader();
            client = new ContentClient(BaseUrl, http, audio);
            var fixturePath = Path.GetFullPath("Packages/com.kruchaang.games.sdk/Tests/Editor/Fixtures/base.sample.json");
            fixtureJson = File.ReadAllText(fixturePath);
        }

        [TearDown]
        public void TearDown()
        {
            client.ReleaseAll();
        }

        [Test]
        public void GetManifest_RequestsManifestWithoutToken()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\",\"publishedAt\":\"2026-01-01T00:00:00Z\"}");

            var manifest = client.GetManifestAsync().Result;

            Assert.AreEqual("https://content.kruchaang.win/dev/manifest.json", http.Requests[0].Url);
            Assert.IsFalse(http.Requests[0].Headers.ContainsKey("Authorization"));
            Assert.AreEqual("a1b2c3d4e5f6", manifest.ContentVersion);
        }

        [Test]
        public void GetManifest_ReadsVersion()
        {
            http.Enqueue(200, "{\"contentVersion\":\"deadbeef1234\",\"publishedAt\":\"2026-02-03T04:05:06Z\"}");

            var manifest = client.GetManifestAsync().Result;

            Assert.AreEqual("deadbeef1234", manifest.ContentVersion);
            Assert.AreEqual("2026-02-03T04:05:06Z", manifest.PublishedAt);
        }

        [Test]
        public void GetBase_RequestsVersionFolder()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);

            client.GetBaseAsync().Wait();

            Assert.AreEqual(2, http.Requests.Count);
            Assert.AreEqual("https://content.kruchaang.win/dev/a1b2c3d4e5f6/base.json", http.Requests[1].Url);
            Assert.IsFalse(http.Requests[1].Headers.ContainsKey("Authorization"));
        }

        [Test]
        public void GetBase_ParsesFixture()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);

            var data = client.GetBaseAsync().Result;

            Assert.AreEqual(1, data.Schema);
            Assert.AreEqual("a1b2c3d4e5f6", data.ContentVersion);
            Assert.AreEqual("th", data.LearnLanguage);
            Assert.AreEqual(1, data.Books.Vocabulary.Count);
            Assert.AreEqual("mix", data.Books.Vocabulary[0].Key);
            Assert.AreEqual(1, data.Books.Sentences.Count);
            Assert.AreEqual(2, data.Words.Count);
            Assert.AreEqual("No Not", data.Words[0].Key);
            Assert.AreEqual("Images/Mix/No Not.png", data.Words[0].Media.Image);
            Assert.AreEqual("SoundWords/Thai/Female/Mix/No Not.mp3", data.Words[0].Media.Sound.Female);
            Assert.AreEqual("SoundWords/Thai/Male/Mix/No Not.mp3", data.Words[0].Media.Sound.Male);
            Assert.AreEqual(1, data.Sentences.Count);
            Assert.AreEqual("s_1", data.Sentences[0].Key);
        }

        [Test]
        public void GetBase_MissingMedia_IsNull()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, "{\"schema\":1,\"contentVersion\":\"a1b2c3d4e5f6\",\"learnLanguage\":\"th\",\"books\":{\"vocabulary\":[],\"sentences\":[]},\"words\":[{\"key\":\"w1\",\"learnWord\":\"a\",\"phonetics\":\"a\",\"translations\":{}}],\"sentences\":[]}");

            var data = client.GetBaseAsync().Result;

            Assert.IsNull(data.Words[0].Media);
        }

        [Test]
        public void GetBase_EmptyMedia_AllPartsNull()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);

            var data = client.GetBaseAsync().Result;
            var media = data.Words[1].Media;

            Assert.IsNotNull(media);
            Assert.IsNull(media.Image);
            Assert.IsNull(media.Sound);
            Assert.IsNull(media.Slow);
            Assert.IsNull(media.Syllables);
        }

        [Test]
        public void GetBase_SoundFemaleOnly_MaleNull()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, "{\"schema\":1,\"contentVersion\":\"a1b2c3d4e5f6\",\"learnLanguage\":\"th\",\"books\":{\"vocabulary\":[],\"sentences\":[]},\"words\":[{\"key\":\"w1\",\"learnWord\":\"a\",\"phonetics\":\"a\",\"translations\":{},\"media\":{\"sound\":{\"female\":\"SoundWords/a.mp3\"}}}],\"sentences\":[]}");

            var data = client.GetBaseAsync().Result;

            Assert.AreEqual("SoundWords/a.mp3", data.Words[0].Media.Sound.Female);
            Assert.IsNull(data.Words[0].Media.Sound.Male);
        }

        [Test]
        public void GetBase_Modifiers_ReadAsFlags()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);

            var data = client.GetBaseAsync().Result;

            Assert.AreEqual(SentenceWordModifiers.MixFiller | SentenceWordModifiers.Replaceable, data.Sentences[0].Words[0].Modifiers);
            Assert.AreEqual(SentenceWordModifiers.None, data.Sentences[0].Words[1].Modifiers);
        }

        [Test]
        public void GetBase_TranslationsKeepPlaceholders()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);

            var data = client.GetBaseAsync().Result;

            Assert.AreEqual("It is {0}", data.Sentences[0].Translations["en"]);
            Assert.AreEqual("Это {0}", data.Sentences[0].Translations["ru"]);
        }

        [Test]
        public void GetBase_UnknownSchema_Fails()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, "{\"schema\":2,\"contentVersion\":\"a1b2c3d4e5f6\",\"learnLanguage\":\"th\",\"books\":{\"vocabulary\":[],\"sentences\":[]},\"words\":[],\"sentences\":[]}");

            var task = client.GetBaseAsync();

            Assert.IsTrue(task.IsFaulted);
            StringAssert.Contains("2", task.Exception.InnerException.Message);
        }

        [Test]
        public void GetBase_SameVersionTwice_DownloadsOnce()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");

            var first = client.GetBaseAsync().Result;
            var second = client.GetBaseAsync().Result;

            Assert.AreSame(first, second);
            Assert.AreEqual(3, http.Requests.Count);
        }

        [Test]
        public void GetBase_NewVersion_DownloadsAgain()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");
            http.Enqueue(200, fixtureJson);
            http.Enqueue(200, "{\"contentVersion\":\"bbbbbbbbbbbb\"}");
            http.Enqueue(200, fixtureJson.Replace("a1b2c3d4e5f6", "bbbbbbbbbbbb"));

            var first = client.GetBaseAsync().Result;
            var second = client.GetBaseAsync().Result;

            Assert.AreNotSame(first, second);
            Assert.AreEqual("bbbbbbbbbbbb", second.ContentVersion);
            Assert.AreEqual(4, http.Requests.Count);
        }

        [Test]
        public void LoadSound_BuildsVersionedEscapedUrl()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");

            var clip = client.LoadSoundAsync("SoundWords/Thai/Female/Mix/Yes.mp3").Result;

            Assert.IsNotNull(clip);
            CollectionAssert.AreEqual(new[] { "https://content.kruchaang.win/dev/a1b2c3d4e5f6/SoundWords/Thai/Female/Mix/Yes.mp3" }, audio.RequestedUrls);
        }

        [Test]
        public void LoadSound_PathWithSpace_EscapesSegment()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");

            client.LoadSoundAsync("SoundWords/Thai/Female/Mix/No Not.mp3").Wait();

            CollectionAssert.AreEqual(new[] { "https://content.kruchaang.win/dev/a1b2c3d4e5f6/SoundWords/Thai/Female/Mix/No%20Not.mp3" }, audio.RequestedUrls);
        }

        [Test]
        public void LoadSound_SamePathTwice_LoadsOnce()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");

            var first = client.LoadSoundAsync("SoundWords/Thai/Female/Mix/Yes.mp3").Result;
            var second = client.LoadSoundAsync("SoundWords/Thai/Female/Mix/Yes.mp3").Result;

            Assert.AreSame(first, second);
            Assert.AreEqual(1, audio.RequestedUrls.Count);
        }

        [Test]
        public void LoadSound_InvalidPath_FailsWithoutRequest()
        {
            var task = client.LoadSoundAsync("../production/manifest.json");

            Assert.IsTrue(task.IsFaulted);
            Assert.IsInstanceOf<ArgumentException>(task.Exception.InnerException);
            Assert.AreEqual(0, http.Requests.Count);
            Assert.AreEqual(0, audio.RequestedUrls.Count);
        }

        [Test]
        public void Release_ThenLoad_LoadsAgain()
        {
            http.Enqueue(200, "{\"contentVersion\":\"a1b2c3d4e5f6\"}");

            var first = client.LoadSoundAsync("SoundWords/Thai/Female/Mix/Yes.mp3").Result;
            client.Release("SoundWords/Thai/Female/Mix/Yes.mp3");
            var second = client.LoadSoundAsync("SoundWords/Thai/Female/Mix/Yes.mp3").Result;

            Assert.AreNotSame(first, second);
            Assert.AreEqual(2, audio.RequestedUrls.Count);
        }
    }
}
