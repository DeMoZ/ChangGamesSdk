using System.Threading.Tasks;

namespace KruChaang.Games
{
    public sealed class HostTokenSource : IAccessTokenSource
    {
        private readonly ProtocolBridge bridge;
        private string token;

        public HostTokenSource(ProtocolBridge bridge)
        {
            this.bridge = bridge;
            token = bridge.Launch?.Token;
        }

        public async Task<string> GetTokenAsync(bool forceRefresh)
        {
            if (!forceRefresh && !string.IsNullOrEmpty(token))
            {
                return token;
            }

            token = await bridge.RequestTokenAsync();
            return token;
        }

        public void ReportUnauthorized()
        {
        }
    }
}
