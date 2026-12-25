using System;
using System.Text;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public static class JwtExpiry
    {
        public static bool TryReadExp(string jwt, out long expUnixSeconds)
        {
            expUnixSeconds = 0;
            if (string.IsNullOrEmpty(jwt))
            {
                return false;
            }

            var parts = jwt.Split('.');
            if (parts.Length != 3 || string.IsNullOrEmpty(parts[1]))
            {
                return false;
            }

            byte[] bytes;
            try
            {
                var payload = parts[1].Replace('-', '+').Replace('_', '/');
                switch (payload.Length % 4)
                {
                    case 2:
                        payload += "==";
                        break;
                    case 3:
                        payload += "=";
                        break;
                    case 1:
                        return false;
                }

                bytes = Convert.FromBase64String(payload);
            }
            catch (FormatException)
            {
                return false;
            }

            var json = Encoding.UTF8.GetString(bytes);
            var token = ProtocolCodec.ParseToken(json);
            if (!(token is JObject obj))
            {
                return false;
            }

            if (obj["exp"] is JValue expVal && expVal.Type == JTokenType.Integer)
            {
                expUnixSeconds = expVal.Value<long>();
                return true;
            }

            return false;
        }
    }
}
