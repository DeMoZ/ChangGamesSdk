using System.Threading.Tasks;

namespace KruChaang.Games
{
    public interface IRealtimeDelay
    {
        Task DelayAsync(double seconds);
    }
}
