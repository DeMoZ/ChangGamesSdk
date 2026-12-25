using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class LaunchInfoTests
    {
        private static JObject Full()
        {
            return JObject.Parse(
                "{\"token\":\"secret-token\",\"env\":\"staging\",\"apiUrl\":\"https://api.kruchaang.win\"," +
                "\"contentUrl\":\"https://content.kruchaang.win/staging/\",\"uiLang\":\"Russian\",\"learnLang\":\"Thai\"," +
                "\"platform\":\"android\",\"safeArea\":{\"top\":24,\"right\":0,\"bottom\":12.5,\"left\":1}," +
                "\"muted\":true,\"isGuest\":true}");
        }

        [Test]
        public void TryParse_FullPayload_ReadsEveryField()
        {
            Assert.IsTrue(LaunchInfo.TryParse(Full(), out var info));
            Assert.AreEqual("secret-token", info.Token);
            Assert.AreEqual(GameEnvironment.Staging, info.Environment);
            Assert.AreEqual("https://api.kruchaang.win", info.ApiUrl);
            Assert.AreEqual("https://content.kruchaang.win/staging/", info.ContentUrl);
            Assert.AreEqual("Russian", info.UiLanguage);
            Assert.AreEqual("Thai", info.LearnLanguage);
            Assert.AreEqual("android", info.Platform);
            Assert.AreEqual(24f, info.SafeArea.Top);
            Assert.AreEqual(0f, info.SafeArea.Right);
            Assert.AreEqual(12.5f, info.SafeArea.Bottom);
            Assert.AreEqual(1f, info.SafeArea.Left);
            Assert.IsTrue(info.Muted);
            Assert.IsTrue(info.IsGuest);
        }

        [Test]
        public void TryParse_MissingToken_False()
        {
            var payload = Full();
            payload.Remove("token");
            Assert.IsFalse(LaunchInfo.TryParse(payload, out _));
        }

        [Test]
        public void TryParse_EmptyToken_False()
        {
            var payload = Full();
            payload["token"] = "";
            Assert.IsFalse(LaunchInfo.TryParse(payload, out _));
        }

        [Test]
        public void TryParse_UnknownEnv_False()
        {
            var payload = Full();
            payload["env"] = "moon";
            Assert.IsFalse(LaunchInfo.TryParse(payload, out _));
        }

        [Test]
        public void TryParse_HttpApiUrl_False()
        {
            var payload = Full();
            payload["apiUrl"] = "http://api.kruchaang.win";
            Assert.IsFalse(LaunchInfo.TryParse(payload, out _));
        }

        [Test]
        public void TryParse_RelativeContentUrl_False()
        {
            var payload = Full();
            payload["contentUrl"] = "/content/";
            Assert.IsFalse(LaunchInfo.TryParse(payload, out _));
        }

        [Test]
        public void TryParse_OptionalFieldsMissing_Defaults()
        {
            var payload = Full();
            foreach (var name in new[] { "uiLang", "learnLang", "platform", "safeArea", "muted", "isGuest" })
            {
                payload.Remove(name);
            }

            Assert.IsTrue(LaunchInfo.TryParse(payload, out var info));
            Assert.IsNull(info.UiLanguage);
            Assert.IsNull(info.LearnLanguage);
            Assert.AreEqual("webgl", info.Platform);
            Assert.AreEqual(0f, info.SafeArea.Top);
            Assert.IsFalse(info.Muted);
            Assert.IsFalse(info.IsGuest);
        }

        [Test]
        public void ToString_DoesNotContainToken()
        {
            LaunchInfo.TryParse(Full(), out var info);
            StringAssert.DoesNotContain("secret-token", info.ToString());
        }
    }
}
