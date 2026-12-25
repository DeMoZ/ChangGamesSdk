using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class HostOriginsTests
    {
        [TestCase("https://kruchaang.win")]
        [TestCase("https://www.kruchaang.win")]
        [TestCase("https://staging.kruchaang.win")]
        [TestCase("https://dev.kruchaang.win")]
        public void IsAllowed_DefaultOrigins_True(string origin)
        {
            Assert.IsTrue(HostOrigins.IsAllowed(origin, null));
        }

        [Test]
        public void IsAllowed_Http_False()
        {
            Assert.IsFalse(HostOrigins.IsAllowed("http://kruchaang.win", null));
        }

        [Test]
        public void IsAllowed_OtherSubdomain_False()
        {
            Assert.IsFalse(HostOrigins.IsAllowed("https://evil.kruchaang.win", null));
        }

        [Test]
        public void IsAllowed_SuffixLookAlike_False()
        {
            Assert.IsFalse(HostOrigins.IsAllowed("https://kruchaang.win.evil.example", null));
        }

        [Test]
        public void IsAllowed_TrailingSlash_False()
        {
            Assert.IsFalse(HostOrigins.IsAllowed("https://kruchaang.win/", null));
        }

        [Test]
        public void IsAllowed_UpperCase_False()
        {
            Assert.IsFalse(HostOrigins.IsAllowed("https://KruChaang.win", null));
        }

        [TestCase(null)]
        [TestCase("")]
        public void IsAllowed_NullOrEmpty_False(string origin)
        {
            Assert.IsFalse(HostOrigins.IsAllowed(origin, new[] { "" }));
        }

        [Test]
        public void IsAllowed_ConfiguredExtraOrigin_True()
        {
            Assert.IsTrue(HostOrigins.IsAllowed("http://localhost:8001", new[] { "http://localhost:8001" }));
        }

        [Test]
        public void IsAllowed_ExtraOriginNotConfigured_False()
        {
            Assert.IsFalse(HostOrigins.IsAllowed("http://localhost:8001", null));
        }
    }
}
