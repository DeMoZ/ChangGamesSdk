using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class EnvironmentTableTests
    {
        [TestCase("dev", GameEnvironment.Dev)]
        [TestCase("staging", GameEnvironment.Staging)]
        [TestCase("production", GameEnvironment.Production)]
        public void TryParse_KnownNames_ReturnsEnvironment(string name, GameEnvironment expected)
        {
            Assert.IsTrue(EnvironmentTable.TryParse(name, out var environment));
            Assert.AreEqual(expected, environment);
            Assert.AreEqual(name, EnvironmentTable.ToWireName(expected));
        }

        [TestCase("")]
        [TestCase("Dev")]
        [TestCase("prod")]
        [TestCase(null)]
        public void TryParse_Unknown_ReturnsFalse(string name)
        {
            Assert.IsFalse(EnvironmentTable.TryParse(name, out _));
        }

        [Test]
        public void Urls_PerEnvironment_MatchTable()
        {
            Assert.AreEqual("https://dev-api.kruchaang.win", EnvironmentTable.ApiUrl(GameEnvironment.Dev));
            Assert.AreEqual("https://api.kruchaang.win", EnvironmentTable.ApiUrl(GameEnvironment.Staging));
            Assert.AreEqual("https://api.kruchaang.win", EnvironmentTable.ApiUrl(GameEnvironment.Production));
            Assert.AreEqual("https://content.kruchaang.win/dev/", EnvironmentTable.ContentUrl(GameEnvironment.Dev));
            Assert.AreEqual("https://content.kruchaang.win/staging/", EnvironmentTable.ContentUrl(GameEnvironment.Staging));
            Assert.AreEqual("https://content.kruchaang.win/production/", EnvironmentTable.ContentUrl(GameEnvironment.Production));
            Assert.AreEqual("https://dev.kruchaang.win/", EnvironmentTable.ChangUrl(GameEnvironment.Dev));
            Assert.AreEqual("https://staging.kruchaang.win/", EnvironmentTable.ChangUrl(GameEnvironment.Staging));
            Assert.AreEqual("https://kruchaang.win/", EnvironmentTable.ChangUrl(GameEnvironment.Production));
        }

        [Test]
        public void FromHostname_DevPrefix_IsDev()
        {
            Assert.AreEqual(GameEnvironment.Dev, EnvironmentTable.FromHostname("dev-mytharmy.kruchaang.win"));
        }

        [TestCase("localhost")]
        [TestCase("127.0.0.1")]
        public void FromHostname_Localhost_IsDev(string host)
        {
            Assert.AreEqual(GameEnvironment.Dev, EnvironmentTable.FromHostname(host));
        }

        [Test]
        public void FromHostname_GameSite_IsProduction()
        {
            Assert.AreEqual(GameEnvironment.Production, EnvironmentTable.FromHostname("mytharmy.kruchaang.win"));
        }

        [Test]
        public void FromHostname_DevWithoutDash_IsProduction()
        {
            Assert.AreEqual(GameEnvironment.Production, EnvironmentTable.FromHostname("devmytharmy.kruchaang.win"));
        }
    }
}
