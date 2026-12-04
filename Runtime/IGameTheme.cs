using TMPro;
using UnityEngine;

namespace KruChaang.Games
{
    public interface IGameTheme
    {
        TMP_FontAsset Font { get; }
        TMP_FontAsset BoldFont { get; }
        Color Accent { get; }
        Color Surface { get; }
        Color Text { get; }
        Color Positive { get; }
        Color Negative { get; }
    }
}
