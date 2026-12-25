using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace KruChaang.Games.Tests
{
    public sealed class FakeAudioClipLoader : IAudioClipLoader
    {
        public List<string> RequestedUrls { get; } = new List<string>();

        public Task<AudioClip> LoadAsync(string url)
        {
            RequestedUrls.Add(url);
            var clip = AudioClip.Create($"clip-{RequestedUrls.Count}", 1, 1, 44100, false);
            return Task.FromResult(clip);
        }
    }
}
