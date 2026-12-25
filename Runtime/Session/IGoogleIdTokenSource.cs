using System.Threading.Tasks;

namespace KruChaang.Games
{
    public enum GoogleSignInStatus
    {
        Success,
        Cancelled,
        Error
    }

    public sealed class GoogleIdTokenResult
    {
        public GoogleSignInStatus Status { get; }
        public string IdToken { get; }
        public string Error { get; }

        public GoogleIdTokenResult(GoogleSignInStatus status, string idToken = null, string error = null)
        {
            Status = status;
            IdToken = idToken;
            Error = error;
        }
    }

    public interface IGoogleIdTokenSource
    {
        Task<GoogleIdTokenResult> RequestIdTokenAsync(string clientId);
    }
}
