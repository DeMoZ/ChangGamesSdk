using UnityEngine;

namespace KruChaang.Games.Testing
{
    public class FakeAudio : IGameAudio
    {
        public bool Muted { get; set; }
        public int PlayCount { get; private set; }
        public AudioClip LastClip { get; private set; }

        public void PlayOneShot(AudioClip clip, float volume)
        {
            PlayCount++;
            LastClip = clip;
        }
    }
}
