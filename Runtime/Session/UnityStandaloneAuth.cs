using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;

namespace KruChaang.Games
{
    public sealed class UnityStandaloneAuth : IStandaloneAuth
    {
        public bool SessionTokenExists => AuthenticationService.Instance.SessionTokenExists;
        public bool IsSignedIn => AuthenticationService.Instance.IsSignedIn;
        public string AccessToken => AuthenticationService.Instance.AccessToken;
        public string PlayerId => AuthenticationService.Instance.PlayerId;

        public bool IsGuest
        {
            get
            {
                if (!IsSignedIn)
                {
                    return false;
                }

                var info = AuthenticationService.Instance.PlayerInfo;
                return info == null || info.Identities == null || info.Identities.Count == 0;
            }
        }

        public async Task InitializeAsync(string environmentName)
        {
            if (UnityServices.State == ServicesInitializationState.Initialized)
            {
                return;
            }

            var options = new InitializationOptions();
            if (!string.IsNullOrEmpty(environmentName))
            {
                options.SetEnvironmentName(environmentName);
            }

            await UnityServices.InitializeAsync(options);
        }

        public Task SignInAnonymouslyAsync()
        {
            return AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public Task SignInWithGoogleAsync(string idToken)
        {
            return AuthenticationService.Instance.SignInWithGoogleAsync(idToken);
        }

        public async Task<bool> TryLinkWithGoogleAsync(string idToken)
        {
            try
            {
                await AuthenticationService.Instance.LinkWithGoogleAsync(idToken);
                return true;
            }
            catch (AuthenticationException ex) when (ex.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
            {
                return false;
            }
        }

        public void SignOut(bool clearCredentials)
        {
            AuthenticationService.Instance.SignOut(clearCredentials);
        }
    }
}
