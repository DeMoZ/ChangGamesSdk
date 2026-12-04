using UnityEngine;

namespace KruChaang.Games
{
    public interface IGameAudio
    {
        bool Muted { get; }
        void PlayOneShot(AudioClip clip, float volume);
    }
}
