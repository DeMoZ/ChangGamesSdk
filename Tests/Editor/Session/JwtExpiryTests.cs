using System;
using System.Text;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class JwtExpiryTests
    {
        [Test]
        public void TryReadExp_ValidToken_ReadsExp()
        {
            var token = MakeJwt("{\"sub\":\"p1\",\"exp\":1760000000}");

            Assert.IsTrue(JwtExpiry.TryReadExp(token, out var exp));
            Assert.AreEqual(1760000000L, exp);
        }

        [Test]
        public void TryReadExp_Base64UrlWithoutPadding_Reads()
        {
            var payload = Base64UrlEncode("{\"exp\":1760000123,\"k\":\"?>?\"}");
            Assert.IsFalse(payload.Contains("="));
            var token = $"{Base64UrlEncode("{\"alg\":\"RS256\"}")}.{payload}.sig";

            Assert.IsTrue(JwtExpiry.TryReadExp(token, out var exp));
            Assert.AreEqual(1760000123L, exp);
        }

        [Test]
        public void TryReadExp_NotThreeParts_False()
        {
            Assert.IsFalse(JwtExpiry.TryReadExp("only.two", out _));
            Assert.IsFalse(JwtExpiry.TryReadExp("one", out _));
            Assert.IsFalse(JwtExpiry.TryReadExp("a.b.c.d", out _));
            Assert.IsFalse(JwtExpiry.TryReadExp(null, out _));
            Assert.IsFalse(JwtExpiry.TryReadExp(string.Empty, out _));
        }

        [Test]
        public void TryReadExp_NoExpClaim_False()
        {
            var token = MakeJwt("{\"sub\":\"p1\"}");

            Assert.IsFalse(JwtExpiry.TryReadExp(token, out _));
        }

        [Test]
        public void TryReadExp_GarbagePayload_False()
        {
            Assert.IsFalse(JwtExpiry.TryReadExp("hdr.!!!notbase64!!!.sig", out _));
            Assert.IsFalse(JwtExpiry.TryReadExp($"hdr.{Base64UrlEncode("not json")}.sig", out _));
        }

        internal static string MakeJwt(string payloadJson)
        {
            return $"{Base64UrlEncode("{\"alg\":\"RS256\"}")}.{Base64UrlEncode(payloadJson)}.sig";
        }

        private static string Base64UrlEncode(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
