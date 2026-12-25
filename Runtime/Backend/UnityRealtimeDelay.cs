using System.Threading.Tasks;
using UnityEngine;

namespace KruChaang.Games
{
    public sealed class UnityRealtimeDelay : IRealtimeDelay
    {
        public async Task DelayAsync(double seconds)
        {
            if (seconds <= 0.0)
            {
                return;
            }

            var deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                await Awaitable.NextFrameAsync();
            }
        }
    }
}
