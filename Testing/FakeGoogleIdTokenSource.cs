using System.Threading.Tasks;

namespace KruChaang.Games.Testing
{
    public sealed class FakeGoogleIdTokenSource : IGoogleIdTokenSource
    {
        public GoogleIdTokenResult NextResult { get; set; } = new GoogleIdTokenResult(GoogleSignInStatus.Success, "fake-google-id-token");
        public string LastClientId { get; private set; }
        public int Calls { get; private set; }

        public Task<GoogleIdTokenResult> RequestIdTokenAsync(string clientId)
        {
            Calls++;
            LastClientId = clientId;
            return Task.FromResult(NextResult);
        }
    }
}
