#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using AOT;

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
            Hostname = ReadString(KcHost_GetHostname());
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
            return ReadString(KcHost_GetFragment());
        }

        public static void ClearFragment()
        {
            KcHost_ClearFragment();
        }

        [MonoPInvokeCallback(typeof(ReceiveCallback))]
        private static void OnReceive(IntPtr data, IntPtr origin, int fromParent)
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

        private static string ReadString(IntPtr pointer)
        {
            return pointer == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(pointer);
        }

        [DllImport("__Internal")]
        private static extern int KcHost_Init(ReceiveCallback callback);

        [DllImport("__Internal")]
        private static extern IntPtr KcHost_GetFragment();

        [DllImport("__Internal")]
        private static extern void KcHost_ClearFragment();

        [DllImport("__Internal")]
        private static extern IntPtr KcHost_GetHostname();

        [DllImport("__Internal")]
        private static extern void KcHost_Send(string json, string targetOrigin);

        [DllImport("__Internal")]
        private static extern void KcHost_Navigate(string url);
    }
}
#endif
