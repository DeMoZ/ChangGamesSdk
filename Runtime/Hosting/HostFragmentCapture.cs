using UnityEngine;

namespace KruChaang.Games
{
    public static class HostFragmentCapture
    {
        public static string RawHash { get; private set; }
        public static HostFragment Captured { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Capture()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RawHash = WebGLHostTransport.ReadFragment();
            Captured = HostFragment.Parse(RawHash, null);
            if (Captured.HasToken)
            {
                WebGLHostTransport.ClearFragment();
            }
#else
            RawHash = null;
            Captured = HostFragment.Parse(null, null);
#endif
        }
    }
}
