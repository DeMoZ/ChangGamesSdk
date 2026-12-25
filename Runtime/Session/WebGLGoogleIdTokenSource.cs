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
        internal const int StatusSuccess = 0;
        internal const int StatusCancelled = 1;
        internal const int StatusError = 2;

        private static int nextRequestId;
        private static int activeRequestId;
        private static TaskCompletionSource<GoogleIdTokenResult> pending;

#if UNITY_WEBGL && !UNITY_EDITOR
        private delegate void GoogleCallback(int requestId, int status, IntPtr valuePtr);

        [DllImport("__Internal")]
        private static extern void KcGoogle_Start(int requestId, string clientId, GoogleCallback callback);

        [MonoPInvokeCallback(typeof(GoogleCallback))]
        private static void OnGoogleResult(int requestId, int status, IntPtr valuePtr)
        {
            var text = valuePtr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(valuePtr);
            CompleteRequest(requestId, status, text);
        }
#endif

        public Task<GoogleIdTokenResult> RequestIdTokenAsync(string clientId)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return StartRequest(requestId => KcGoogle_Start(requestId, clientId, OnGoogleResult));
#else
            return Task.FromResult(new GoogleIdTokenResult(GoogleSignInStatus.Error, null, "Google sign-in popup is only available in WebGL builds."));
#endif
        }

        internal static Task<GoogleIdTokenResult> StartRequest(Action<int> start)
        {
            var previous = pending;
            var current = new TaskCompletionSource<GoogleIdTokenResult>();
            var requestId = ++nextRequestId;
            activeRequestId = requestId;
            pending = current;
            previous?.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Cancelled));
            start(requestId);
            return current.Task;
        }

        internal static void CompleteRequest(int requestId, int status, string value)
        {
            if (requestId != activeRequestId || pending == null)
            {
                return;
            }

            var current = pending;
            pending = null;
            switch (status)
            {
                case StatusSuccess:
                    current.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Success, value));
                    break;
                case StatusCancelled:
                    current.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Cancelled));
                    break;
                default:
                    current.TrySetResult(new GoogleIdTokenResult(GoogleSignInStatus.Error, null, value));
                    break;
            }
        }
    }
}
