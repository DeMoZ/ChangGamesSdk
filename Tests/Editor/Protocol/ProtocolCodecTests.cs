using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace KruChaang.Games.Tests
{
    public class ProtocolCodecTests
    {
        [Test]
        public void Parse_ValidMessage_ReadsVersionTypeIdPayload()
        {
            var envelope = ProtocolCodec.Parse("{\"v\":1,\"type\":\"auth.token\",\"id\":\"g1\",\"payload\":{\"token\":\"t\"}}");
            Assert.AreEqual(1, envelope.Version);
            Assert.AreEqual("auth.token", envelope.Type);
            Assert.AreEqual("g1", envelope.Id);
            Assert.AreEqual("t", (string)envelope.Payload["token"]);
        }

        [Test]
        public void Parse_HugeVersion_IsWrongVersion()
        {
            var envelope = ProtocolCodec.Parse("{\"v\":123456789012345678901234567890,\"type\":\"pause\"}");
            Assert.IsNotNull(envelope);
            Assert.AreNotEqual(1, envelope.Version);
        }

        [Test]
        public void Parse_VersionWrapsTo1_IsWrongVersion()
        {
            var envelope = ProtocolCodec.Parse("{\"v\":4294967297,\"type\":\"pause\"}");
            Assert.AreNotEqual(1, envelope.Version);
        }

        [Test]
        public void Parse_NotJson_ReturnsNull()
        {
            Assert.IsNull(ProtocolCodec.Parse("hello"));
        }

        [Test]
        public void Parse_JsonArray_ReturnsNull()
        {
            Assert.IsNull(ProtocolCodec.Parse("[1,2]"));
        }

        [Test]
        public void Parse_JsonString_ReturnsNull()
        {
            Assert.IsNull(ProtocolCodec.Parse("\"launch\""));
        }

        [Test]
        public void Parse_MissingType_ReturnsNull()
        {
            Assert.IsNull(ProtocolCodec.Parse("{\"v\":1,\"payload\":{}}"));
        }

        [Test]
        public void Parse_NonStringType_ReturnsNull()
        {
            Assert.IsNull(ProtocolCodec.Parse("{\"v\":1,\"type\":5,\"payload\":{}}"));
        }

        [Test]
        public void Parse_MissingPayload_IsEmptyObject()
        {
            var envelope = ProtocolCodec.Parse("{\"v\":1,\"type\":\"pause\"}");
            Assert.IsNotNull(envelope.Payload);
            Assert.AreEqual(0, envelope.Payload.Count);
        }

        [Test]
        public void Parse_MissingVersion_IsVersionZero()
        {
            Assert.AreEqual(0, ProtocolCodec.Parse("{\"type\":\"pause\"}").Version);
        }

        [Test]
        public void Parse_ExtraFields_AreIgnored()
        {
            var envelope = ProtocolCodec.Parse("{\"v\":1,\"type\":\"pause\",\"extra\":[1],\"payload\":{\"x\":1}}");
            Assert.AreEqual("pause", envelope.Type);
        }

        [Test]
        public void Serialize_Ready_ExactJson()
        {
            var json = ProtocolCodec.Serialize(MessageTypes.Ready, null, new JObject { ["protocol"] = 1 });
            Assert.AreEqual("{\"v\":1,\"type\":\"ready\",\"payload\":{\"protocol\":1}}", json);
        }

        [Test]
        public void Serialize_WithId_WritesId()
        {
            var json = ProtocolCodec.Serialize(MessageTypes.AuthRefresh, "g7", null);
            Assert.AreEqual("{\"v\":1,\"type\":\"auth.refresh\",\"id\":\"g7\",\"payload\":{}}", json);
        }

        [Test]
        public void Serialize_ThenParse_RoundTrips()
        {
            var json = ProtocolCodec.Serialize(MessageTypes.Exit, "g2", new JObject { ["reason"] = "player" });
            var envelope = ProtocolCodec.Parse(json);
            Assert.AreEqual(MessageTypes.Exit, envelope.Type);
            Assert.AreEqual("g2", envelope.Id);
            Assert.AreEqual("player", (string)envelope.Payload["reason"]);
            Assert.AreEqual(1, envelope.Version);
        }
    }
}
