using System;
using System.Threading.Tasks;

namespace KruChaang.Games.Testing
{
    public sealed class FakeStandaloneAuth : IStandaloneAuth
    {
        private int nextTokenNumber = 1;

        public string InitializedEnvironment { get; private set; }
        public bool SessionTokenExists { get; set; }
        public bool IsSignedIn { get; private set; }
        public string AccessToken { get; set; }
        public string PlayerId { get; set; }
        public bool IsGuest { get; set; }

        public string CachedPlayerId { get; set; } = "cached-player";
        public bool CachedIsGuest { get; set; }
        public string GuestPlayerId { get; set; } = "guest-player";
        public string GooglePlayerId { get; set; } = "google-player";
        public bool LinkReturnsAlreadyLinked { get; set; }
        public string NextAccessToken { get; set; }
        public int SignInAnonymouslyCalls { get; private set; }
        public int SignInWithGoogleCalls { get; private set; }
        public int LinkWithGoogleCalls { get; private set; }
        public int SignOutCalls { get; private set; }
        public bool LastSignOutClearedCredentials { get; private set; }

        public Task InitializeAsync(string environmentName)
        {
            InitializedEnvironment = environmentName;
            return Task.CompletedTask;
        }

        public Task SignInAnonymouslyAsync()
        {
            if (IsSignedIn)
            {
                throw new InvalidOperationException("Already signed in.");
            }

            SignInAnonymouslyCalls++;
            if (SessionTokenExists)
            {
                PlayerId = CachedPlayerId;
                IsGuest = CachedIsGuest;
            }
            else
            {
                PlayerId = GuestPlayerId;
                IsGuest = true;
                CachedPlayerId = GuestPlayerId;
                CachedIsGuest = true;
                SessionTokenExists = true;
            }

            IsSignedIn = true;
            AccessToken = TakeToken();
            return Task.CompletedTask;
        }

        public Task SignInWithGoogleAsync(string idToken)
        {
            if (IsSignedIn)
            {
                throw new InvalidOperationException("Already signed in.");
            }

            SignInWithGoogleCalls++;
            PlayerId = GooglePlayerId;
            IsGuest = false;
            CachedPlayerId = GooglePlayerId;
            CachedIsGuest = false;
            IsSignedIn = true;
            SessionTokenExists = true;
            AccessToken = TakeToken();
            return Task.CompletedTask;
        }

        public Task<bool> TryLinkWithGoogleAsync(string idToken)
        {
            LinkWithGoogleCalls++;
            if (LinkReturnsAlreadyLinked)
            {
                return Task.FromResult(false);
            }

            IsGuest = false;
            CachedPlayerId = PlayerId;
            CachedIsGuest = false;
            return Task.FromResult(true);
        }

        public void SignOut(bool clearCredentials)
        {
            SignOutCalls++;
            LastSignOutClearedCredentials = clearCredentials;
            IsSignedIn = false;
            IsGuest = false;
            AccessToken = null;
            if (clearCredentials)
            {
                PlayerId = null;
                SessionTokenExists = false;
            }
        }

        private string TakeToken()
        {
            if (!string.IsNullOrEmpty(NextAccessToken))
            {
                var token = NextAccessToken;
                NextAccessToken = null;
                return token;
            }

            return $"standalone-token-{nextTokenNumber++}";
        }
    }
}
