using System.Threading.Tasks;

namespace KruChaang.Games
{
    public interface IStandaloneAuth
    {
        bool SessionTokenExists { get; }
        bool IsSignedIn { get; }
        string AccessToken { get; }
        string PlayerId { get; }
        bool IsGuest { get; }
        Task InitializeAsync(string environmentName);
        Task SignInAnonymouslyAsync();
        Task SignInWithGoogleAsync(string idToken);
        Task<bool> TryLinkWithGoogleAsync(string idToken);
        void SignOut(bool clearCredentials);
    }
}
