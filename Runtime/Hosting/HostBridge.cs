using System;
using System.Threading.Tasks;
using UnityEngine;

namespace KruChaang.Games
{
    public sealed class HostBridge : MonoBehaviour
    {
        private static HostBridge instance;

        private readonly TaskCompletionSource<HostStartResult> started = new TaskCompletionSource<HostStartResult>();

        public static HostBridge Instance => instance;

        public ProtocolBridge Protocol { get; private set; }
        public Task<HostStartResult> Started => started.Task;
        public HostMode Mode => Protocol.Mode;
        public LaunchInfo Launch => Protocol.Launch;
        public bool IsHosted => Protocol.IsHosted;

        public event Action Paused
        {
            add => Protocol.Paused += value;
            remove => Protocol.Paused -= value;
        }

        public event Action Resumed
        {
            add => Protocol.Resumed += value;
            remove => Protocol.Resumed -= value;
        }

        public event Action BackRequested
        {
            add => Protocol.BackRequested += value;
            remove => Protocol.BackRequested -= value;
        }

        public static HostBridge Create(HostBridgeOptions options = null)
        {
            if (instance != null)
            {
                throw new InvalidOperationException("HostBridge was already created for this page.");
            }

            options = options ?? new HostBridgeOptions();
            var gameObject = new GameObject("KruChaangHostBridge") { hideFlags = HideFlags.HideInHierarchy };
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }

            var bridge = gameObject.AddComponent<HostBridge>();
            instance = bridge;
            bridge.Initialize(options);
            return bridge;
        }

        public Task<string> RequestTokenAsync()
        {
            return Protocol.RequestTokenAsync();
        }

        public Task<PurchaseResult> RequestPurchaseAsync(string productId)
        {
            return Protocol.RequestPurchaseAsync(productId);
        }

        public bool RequestSignIn()
        {
            return Protocol.RequestSignIn();
        }

        public bool Exit(string reason = null)
        {
            return Protocol.Exit(reason);
        }

        private void Initialize(HostBridgeOptions options)
        {
            var transport = options.Transport ?? CreateDefaultTransport();
            Action<string> log = null;
            if (options.LogTraffic)
            {
                log = line => Debug.Log($"[KruChaang.Games] {line}");
            }

            Protocol = new ProtocolBridge(transport, options.ExtraHostOrigins, log);
            Protocol.Resolved += result => started.TrySetResult(result);
            HostFragmentCapture.EnsureCaptured();
            var hash = options.Fragment ?? HostFragmentCapture.RawHash;
            Protocol.Start(HostFragment.Parse(hash, options.ExtraHostOrigins), Time.realtimeSinceStartupAsDouble);
        }

        private static IHostTransport CreateDefaultTransport()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGLHostTransport();
#else
            return new NullHostTransport();
#endif
        }

        private void Update()
        {
            Protocol.Tick(Time.realtimeSinceStartupAsDouble);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
