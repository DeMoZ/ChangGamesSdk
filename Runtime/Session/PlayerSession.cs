using System;
using System.Threading.Tasks;

namespace KruChaang.Games
{
    public enum SessionState
    {
        NeedsSignIn,
        SignedIn
    }

    public sealed class PlayerSession : IAccessTokenSource
    {
        private const long RefreshLeewaySeconds = 300;

        private readonly ProtocolBridge bridge;
        private readonly PlayerSessionOptions options;
        private readonly IStandaloneAuth standaloneAuth;
        private readonly IGoogleIdTokenSource googleIdTokenSource;
        private readonly Func<long> utcNow;
        private HostMode hostMode;
        private string hostToken;
        private bool standaloneInitialized;

        public SessionState State { get; private set; }
        public bool IsHosted { get; private set; }
        public bool IsGuest { get; private set; }
        public GameEnvironment Environment { get; private set; }
        public string ApiUrl { get; private set; }
        public string ContentUrl { get; private set; }
        public string UiLanguage { get; private set; }
        public string LearnLanguage { get; private set; }
        public BackendClient Backend { get; private set; }
        public ContentClient Content { get; private set; }
        public string PlayerId => IsHosted ? null : standaloneAuth.PlayerId;

        public event Action Changed;
        public event Action TokenExpiring;

        private PlayerSession(ProtocolBridge bridge, PlayerSessionOptions options)
        {
            this.bridge = bridge;
            this.options = options ?? new PlayerSessionOptions();
            standaloneAuth = this.options.StandaloneAuth ?? new UnityStandaloneAuth();
            googleIdTokenSource = this.options.GoogleIdTokenSource ?? new WebGLGoogleIdTokenSource();
            utcNow = this.options.UtcNowUnixSeconds ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        public static async Task<PlayerSession> CreateAsync(HostBridge bridge, PlayerSessionOptions options = null)
        {
            if (bridge == null)
            {
                throw new ArgumentNullException(nameof(bridge));
            }

            var start = await bridge.Started;
            return await CreateAsync(bridge.Protocol, start, options);
        }

        public static async Task<PlayerSession> CreateAsync(ProtocolBridge bridge, HostStartResult start, PlayerSessionOptions options = null)
        {
            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            var session = new PlayerSession(bridge, options);
            await session.InitializeAsync(start);
            return session;
        }

        public async Task<string> GetTokenAsync(bool forceRefresh)
        {
            if (IsHosted)
            {
                var needsRefresh = forceRefresh
                    || !JwtExpiry.TryReadExp(hostToken, out var exp)
                    || exp - utcNow() < RefreshLeewaySeconds;
                if (needsRefresh)
                {
                    if (hostMode == HostMode.Bridge)
                    {
                        hostToken = await bridge.RequestTokenAsync();
                    }
                    else if (hostMode == HostMode.Navigate)
                    {
                        TokenExpiring?.Invoke();
                    }
                }

                return hostToken;
            }

            if (forceRefresh && standaloneAuth.SessionTokenExists)
            {
                if (standaloneAuth.IsSignedIn)
                {
                    standaloneAuth.SignOut(false);
                }

                await standaloneAuth.SignInAnonymouslyAsync();
            }

            return standaloneAuth.AccessToken;
        }

        public void ReportUnauthorized()
        {
            if (IsHosted)
            {
                hostToken = null;
                hostMode = HostMode.Standalone;
                IsHosted = false;
                IsGuest = false;
                SetState(SessionState.NeedsSignIn);
                return;
            }

            if (standaloneInitialized)
            {
                standaloneAuth.SignOut(true);
            }

            IsGuest = false;
            SetState(SessionState.NeedsSignIn);
        }

        public void ReturnForNewToken()
        {
            if (!IsHosted || hostMode != HostMode.Navigate || bridge == null)
            {
                return;
            }

            var baseUrl = bridge.NavigateExitUrl ?? $"{EnvironmentTable.ChangUrl(Environment)}#games";
            var hashIndex = baseUrl.IndexOf('#');
            var withoutFragment = hashIndex >= 0 ? baseUrl.Substring(0, hashIndex) : baseUrl;
            var gameId = options.GameId ?? string.Empty;
            var target = $"{withoutFragment}#game={Uri.EscapeDataString(gameId)}";
            bridge.Transport.Navigate(target);
        }

        public async Task SignInAsGuestAsync()
        {
            await EnsureStandaloneInitializedAsync();
            await standaloneAuth.SignInAnonymouslyAsync();
            IsGuest = standaloneAuth.IsGuest;
            SetState(SessionState.SignedIn);
        }

        public async Task SignInWithGoogleAsync()
        {
            var clientId = RequireGoogleClientId();
            var result = await googleIdTokenSource.RequestIdTokenAsync(clientId);
            if (result.Status == GoogleSignInStatus.Cancelled)
            {
                return;
            }

            if (result.Status != GoogleSignInStatus.Success || string.IsNullOrEmpty(result.IdToken))
            {
                throw new InvalidOperationException(result.Error ?? "Google sign-in failed.");
            }

            await EnsureStandaloneInitializedAsync();
            await standaloneAuth.SignInWithGoogleAsync(result.IdToken);
            IsGuest = standaloneAuth.IsGuest;
            SetState(SessionState.SignedIn);
        }

        public async Task ContinueWithGoogleAsync()
        {
            var clientId = RequireGoogleClientId();
            var result = await googleIdTokenSource.RequestIdTokenAsync(clientId);
            if (result.Status == GoogleSignInStatus.Cancelled)
            {
                return;
            }

            if (result.Status != GoogleSignInStatus.Success || string.IsNullOrEmpty(result.IdToken))
            {
                throw new InvalidOperationException(result.Error ?? "Google sign-in failed.");
            }

            await EnsureStandaloneInitializedAsync();
            var linked = await standaloneAuth.TryLinkWithGoogleAsync(result.IdToken);
            if (!linked)
            {
                standaloneAuth.SignOut(true);
                await standaloneAuth.SignInWithGoogleAsync(result.IdToken);
            }

            IsGuest = standaloneAuth.IsGuest;
            SetState(SessionState.SignedIn);
        }

        public void SignOut()
        {
            if (IsHosted)
            {
                return;
            }

            standaloneAuth.SignOut(true);
            IsGuest = false;
            SetState(SessionState.NeedsSignIn);
        }

        public async Task<PurchaseOutcome> PurchaseAsync(string productId)
        {
            if (!IsHosted || bridge == null)
            {
                return new PurchaseOutcome(PurchaseResult.NotAvailable, false);
            }

            var result = await bridge.RequestPurchaseAsync(productId);
            if (result != PurchaseResult.Success)
            {
                return new PurchaseOutcome(result, false);
            }

            var owned = await Backend.GetEntitlementsAsync();
            var isOwned = owned != null && owned.Contains(productId);
            return new PurchaseOutcome(result, isOwned);
        }

        public bool RequestSignIn()
        {
            return IsHosted && bridge != null && bridge.RequestSignIn();
        }

        private async Task InitializeAsync(HostStartResult start)
        {
            var http = options.HttpTransport ?? new UnityWebRequestTransport();
            if (start.IsHosted && start.Launch != null)
            {
                IsHosted = true;
                hostMode = start.Mode;
                hostToken = start.Launch.Token;
                IsGuest = start.Launch.IsGuest;
                Environment = start.Launch.Environment;
                ApiUrl = start.Launch.ApiUrl;
                ContentUrl = start.Launch.ContentUrl;
                UiLanguage = start.Launch.UiLanguage;
                LearnLanguage = start.Launch.LearnLanguage;
                State = SessionState.SignedIn;
                Backend = new BackendClient(ApiUrl, http, this, options.Log, options.Delay);
                Content = new ContentClient(ContentUrl, http, options.AudioClipLoader);
                return;
            }

            IsHosted = false;
            hostMode = HostMode.Standalone;
            var hostname = options.Hostname ?? bridge?.Transport?.Hostname;
            Environment = string.IsNullOrEmpty(hostname)
                ? options.EditorEnvironment
                : EnvironmentTable.FromHostname(hostname);
            ApiUrl = EnvironmentTable.ApiUrl(Environment);
            ContentUrl = EnvironmentTable.ContentUrl(Environment);
            Backend = new BackendClient(ApiUrl, http, this, options.Log, options.Delay);
            Content = new ContentClient(ContentUrl, http, options.AudioClipLoader);

            await EnsureStandaloneInitializedAsync();
            if (standaloneAuth.SessionTokenExists)
            {
                await standaloneAuth.SignInAnonymouslyAsync();
                IsGuest = standaloneAuth.IsGuest;
                State = SessionState.SignedIn;
            }
            else
            {
                IsGuest = false;
                State = SessionState.NeedsSignIn;
            }
        }

        private async Task EnsureStandaloneInitializedAsync()
        {
            if (standaloneInitialized)
            {
                return;
            }

            await standaloneAuth.InitializeAsync(EnvironmentTable.ToWireName(Environment));
            standaloneInitialized = true;
        }

        private string RequireGoogleClientId()
        {
            if (string.IsNullOrWhiteSpace(options.GoogleWebClientId))
            {
                throw new InvalidOperationException("GoogleWebClientId is required for Google sign-in.");
            }

            return options.GoogleWebClientId;
        }

        private void SetState(SessionState next)
        {
            State = next;
            Changed?.Invoke();
        }
    }
}
