using System;
using NUnit.Framework;
using UnityEngine;

namespace KruChaang.Games.Tests
{
    public class HostBridgeTests
    {
        private HostBridge bridge;

        [TearDown]
        public void TearDown()
        {
            if (bridge != null)
            {
                UnityEngine.Object.DestroyImmediate(bridge.gameObject);
                bridge = null;
            }
        }

        [Test]
        public void Create_Twice_Throws()
        {
            bridge = HostBridge.Create(new HostBridgeOptions { Fragment = "" });
            Assert.Throws<InvalidOperationException>(() => HostBridge.Create());
        }

        [Test]
        public void Create_NullTransportNoFragment_StartedIsStandalone()
        {
            bridge = HostBridge.Create();
            Assert.IsTrue(bridge.Started.IsCompleted);
            Assert.AreEqual(HostMode.Standalone, bridge.Started.Result.Mode);
            Assert.IsFalse(bridge.IsHosted);
        }

        [Test]
        public void Create_RecordingTransportBridgeFragment_SendsReady()
        {
            var transport = new RecordingTransport();
            bridge = HostBridge.Create(new HostBridgeOptions { Transport = transport, Fragment = "#host=chang&v=1" });
            Assert.IsFalse(bridge.Started.IsCompleted);
            Assert.AreEqual(4, transport.SentEnvelopes("ready").Count);
        }

        [Test]
        public void Create_AfterDestroy_Works()
        {
            bridge = HostBridge.Create();
            UnityEngine.Object.DestroyImmediate(bridge.gameObject);
            bridge = HostBridge.Create();
            Assert.IsNotNull(bridge);
        }
    }
}
