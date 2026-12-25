using UnityEngine;

namespace KruChaang.Games
{
    internal static class HostFragmentCapture
    {
        private static bool captured;

        internal static string RawHash { get; private set; }

        internal static void EnsureCaptured()
        {
            if (captured)
            {
                return;
            }

            captured = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            RawHash = WebGLHostTransport.ReadFragment();
            if (HostFragment.Parse(RawHash, null).HasToken)
            {
                WebGLHostTransport.ClearFragment();
            }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Capture()
        {
            EnsureCaptured();
        }
    }
}
