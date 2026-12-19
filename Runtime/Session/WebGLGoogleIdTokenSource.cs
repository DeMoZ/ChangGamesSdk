using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
#if UNITY_WEBGL && !UNITY_EDITOR
using AOT;
#endif

namespace KruChaang.Games
{
    public sealed class WebGLGoogleIdTokenSource : IGoogleIdTokenSource
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        private const int StatusSuccess = 0;
        private const int StatusCancelled = 1;

        private delegate void GoogleCallback(int status, IntPtr valuePtr);

        [DllImport("__Internal")]
        private static extern void KcGoogle_Start(string clientId, GoogleCallback callback);

        private static TaskCompletionSource<GoogleIdTokenResult> pending;

        [MonoPInvokeCallback(typeof(GoogleCallback))]
        private static void OnGoogleResult(int status, IntPtr valuePtr)
        {
            var current = pending;
            pending = null;
            if (current == null)
            {
                return;
            }

            var text = valuePtr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(valuePtr);
            switch (status)
            {
                case StatusSuccess:
                    current.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Success, text));
                    break;
                case StatusCancelled:
                    current.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Cancelled));
                    break;
                default:
                    current.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Error, null, text));
                    break;
            }
        }
#endif

        public Task<GoogleIdTokenResult> RequestIdTokenAsync(string clientId)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var previous = pending;
            pending = new TaskCompletionSource<GoogleIdTokenResult>();
            previous?.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Cancelled));
            KcGoogle_Start(clientId, OnGoogleResult);
            return pending.Task;
#else
            return Task.FromResult(new GoogleIdTokenResult(GoogleSignInStatus.Error, null, "Google sign-in popup is only available in WebGL builds."));
#endif
        }
    }
}
