using System.Threading.Tasks;
using UnityEngine;

namespace KruChaang.Games
{
    public interface IAudioClipLoader
    {
        Task<AudioClip> LoadAsync(string url);
    }
}
