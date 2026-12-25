#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;

namespace KruChaang.Games
{
    public sealed class WebGLHostTransport : IHostTransport
    {
        private delegate void ReceiveCallback(IntPtr data, IntPtr origin, int fromParent);

        private static WebGLHostTransport instance;

        private readonly HostChannel channel;

        public HostChannel Channel => channel;
        public string Hostname { get; }

        public event Action<InboundMessage> Received;

        public WebGLHostTransport()
        {
            instance = this;
            channel = (HostChannel)KcHost_Init(OnReceive);
            Hostname = KcHost_GetHostname() ?? string.Empty;
        }

        public void Send(string json, string targetOrigin)
        {
            KcHost_Send(json, targetOrigin);
        }

        public void Navigate(string url)
        {
            KcHost_Navigate(url);
        }

        public static string ReadFragment()
        {
            return KcHost_GetFragment() ?? string.Empty;
        }

        public static void ClearFragment()
        {
            KcHost_ClearFragment();
        }

        [MonoPInvokeCallback(typeof(ReceiveCallback))]
        private static void OnReceive(IntPtr data, IntPtr origin, int fromParent)
        {
            try
            {
                var current = instance;
                if (current == null)
                {
                    return;
                }

                var originText = Marshal.PtrToStringUTF8(origin);
                current.Received?.Invoke(new InboundMessage(
                    Marshal.PtrToStringUTF8(data),
                    string.IsNullOrEmpty(originText) ? null : originText,
                    fromParent != 0,
                    current.channel));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        [DllImport("__Internal")]
        private static extern int KcHost_Init(ReceiveCallback callback);

        [DllImport("__Internal")]
        private static extern string KcHost_GetFragment();

        [DllImport("__Internal")]
        private static extern void KcHost_ClearFragment();

        [DllImport("__Internal")]
        private static extern string KcHost_GetHostname();

        [DllImport("__Internal")]
        private static extern void KcHost_Send(string json, string targetOrigin);

        [DllImport("__Internal")]
        private static extern void KcHost_Navigate(string url);
    }
}
#endif
