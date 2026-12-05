using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class HostFragmentTests
    {
        [Test]
        public void Parse_HostChangV1_IsBridge()
        {
            var fragment = HostFragment.Parse("#host=chang&v=1", null);
            Assert.AreEqual(HostMode.Bridge, fragment.Mode);
            Assert.IsFalse(fragment.HasToken);
        }

        [Test]
        public void Parse_LeadingHashOptional_SameResult()
        {
            Assert.AreEqual(HostMode.Bridge, HostFragment.Parse("host=chang&v=1", null).Mode);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("#")]
        public void Parse_NullOrEmpty_IsStandalone(string hash)
        {
            Assert.AreEqual(HostMode.Standalone, HostFragment.Parse(hash, null).Mode);
        }

        [Test]
        public void Parse_OtherHost_IsStandalone()
        {
            Assert.AreEqual(HostMode.Standalone, HostFragment.Parse("#host=other&v=1", null).Mode);
        }

        [Test]
        public void Parse_VersionTwo_IsStandalone()
        {
            Assert.AreEqual(HostMode.Standalone, HostFragment.Parse("#host=chang&v=2", null).Mode);
        }

        [Test]
        public void Parse_VersionMissing_IsStandalone()
        {
            Assert.AreEqual(HostMode.Standalone, HostFragment.Parse("#host=chang", null).Mode);
        }

        [Test]
        public void Parse_TokenAndEnv_IsNavigate()
        {
            var fragment = HostFragment.Parse("#host=chang&v=1&token=abc.def.ghi&env=dev", null);
            Assert.AreEqual(HostMode.Navigate, fragment.Mode);
            Assert.AreEqual("abc.def.ghi", fragment.Token);
            Assert.AreEqual(GameEnvironment.Dev, fragment.Environment);
            Assert.IsTrue(fragment.HasToken);
        }

        [Test]
        public void Parse_PercentEncoded_IsDecoded()
        {
            var fragment = HostFragment.Parse("#host=chang&v=1&token=a%2Bb%3Dc&env=staging", null);
            Assert.AreEqual("a+b=c", fragment.Token);
            Assert.AreEqual(GameEnvironment.Staging, fragment.Environment);
        }

        [Test]
        public void Parse_TokenWithUnknownEnv_IsStandaloneWithHasToken()
        {
            var fragment = HostFragment.Parse("#host=chang&v=1&token=abc&env=moon", null);
            Assert.AreEqual(HostMode.Standalone, fragment.Mode);
            Assert.IsTrue(fragment.HasToken);
            Assert.IsNull(fragment.Token);
        }

        [Test]
        public void Parse_ReturnAllowed_IsKept()
        {
            var fragment = HostFragment.Parse(
                "#host=chang&v=1&token=abc&env=dev&return=https%3A%2F%2Fdev.kruchaang.win%2F%23games", null);
            Assert.AreEqual("https://dev.kruchaang.win/#games", fragment.ReturnUrl);
            Assert.AreEqual("https://dev.kruchaang.win/#games", fragment.ExitUrl);
        }

        [Test]
        public void Parse_ReturnOutsideAllowlist_IsDropped()
        {
            var fragment = HostFragment.Parse(
                "#host=chang&v=1&token=abc&env=dev&return=https%3A%2F%2Fevil.example%2F", null);
            Assert.IsNull(fragment.ReturnUrl);
            Assert.AreEqual("https://dev.kruchaang.win/#games", fragment.ExitUrl);
        }

        [Test]
        public void Parse_ReturnUpperCaseHost_FallsBackToChangGames()
        {
            var fragment = HostFragment.Parse(
                "#host=chang&v=1&token=abc&env=dev&return=https%3A%2F%2FDEV.kruchaang.win%2F%23games", null);
            Assert.IsNull(fragment.ReturnUrl);
            Assert.AreEqual("https://dev.kruchaang.win/#games", fragment.ExitUrl);
        }

        [Test]
        public void Parse_ReturnUserInfoTrick_FallsBackToChangGames()
        {
            var fragment = HostFragment.Parse(
                "#host=chang&v=1&token=abc&env=dev&return=https%3A%2F%2Fdev.kruchaang.win%40evil.example%2F", null);
            Assert.IsNull(fragment.ReturnUrl);
            Assert.AreEqual("https://dev.kruchaang.win/#games", fragment.ExitUrl);
        }

        [Test]
        public void Parse_ReturnExtraOrigin_IsKept()
        {
            var fragment = HostFragment.Parse(
                "#host=chang&v=1&token=abc&env=dev&return=http%3A%2F%2Flocalhost%3A8001%2Fparent.html",
                new[] { "http://localhost:8001" });
            Assert.AreEqual("http://localhost:8001/parent.html", fragment.ReturnUrl);
        }

        [Test]
        public void ExitUrl_NoReturn_IsChangGames()
        {
            var fragment = HostFragment.Parse("#host=chang&v=1&token=abc&env=dev", null);
            Assert.AreEqual("https://dev.kruchaang.win/#games", fragment.ExitUrl);
        }
    }
}
