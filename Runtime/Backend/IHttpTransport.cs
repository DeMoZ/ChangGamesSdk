using System.Threading.Tasks;

namespace KruChaang.Games
{
    public interface IHttpTransport
    {
        Task<HttpResponse> SendAsync(HttpRequest request);
    }
}
