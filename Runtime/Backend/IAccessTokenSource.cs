using System.Threading.Tasks;

namespace KruChaang.Games
{
    public interface IAccessTokenSource
    {
        Task<string> GetTokenAsync(bool forceRefresh);
        void ReportUnauthorized();
    }
}
