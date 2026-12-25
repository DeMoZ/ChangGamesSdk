using System.Collections.Generic;
using System.Threading.Tasks;

namespace KruChaang.Games.Testing
{
    public sealed class ImmediateDelay : IRealtimeDelay
    {
        public List<double> Waits { get; } = new List<double>();

        public Task DelayAsync(double seconds)
        {
            Waits.Add(seconds);
            return Task.CompletedTask;
        }
    }
}
