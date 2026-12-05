using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KruChaang.Games
{
    public static class ProtocolCodec
    {
        public const int Version = 1;

        public static Envelope Parse(string json)
        {
            var token = ParseToken(json);
            if (!(token is JObject root))
            {
                return null;
            }

            if (!(root["type"] is JValue typeValue) || typeValue.Type != JTokenType.String)
            {
                return null;
            }

            var envelope = new Envelope { Type = (string)typeValue };
            if (root["v"] is JValue versionValue && versionValue.Type == JTokenType.Integer)
            {
                envelope.Version = versionValue.Value is long number && number == Version ? Version : -1;
            }

            if (root["id"] is JValue idValue && idValue.Type == JTokenType.String)
            {
                envelope.Id = (string)idValue;
            }

            if (root["payload"] is JObject payload)
            {
                envelope.Payload = payload;
            }

            return envelope;
        }

        public static string Serialize(string type, string id, JObject payload)
        {
            var root = new JObject
            {
                ["v"] = Version,
                ["type"] = type
            };
            if (id != null)
            {
                root["id"] = id;
            }

            root["payload"] = payload ?? new JObject();
            return root.ToString(Formatting.None);
        }

        public static JToken ParseToken(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                using (var reader = new JsonTextReader(new StringReader(json)))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    var token = JToken.ReadFrom(reader);
                    return reader.Read() ? null : token;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
