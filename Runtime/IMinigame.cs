using UnityEngine;

namespace KruChaang.Games
{
    public interface IMinigame
    {
        void Launch(IGameHost host, RectTransform root);
        void SetPaused(bool paused);
        void End();
    }
}
