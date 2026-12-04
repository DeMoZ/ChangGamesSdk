using TMPro;
using UnityEngine;

namespace KruChaang.Games.Testing
{
    public class FakeTheme : IGameTheme
    {
        public TMP_FontAsset Font => TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
        public TMP_FontAsset BoldFont => Font;
        public Color Accent { get; set; } = new Color(0.20f, 0.55f, 0.95f);
        public Color Surface { get; set; } = new Color(0.95f, 0.95f, 0.95f);
        public Color Text { get; set; } = new Color(0.10f, 0.10f, 0.10f);
        public Color Positive { get; set; } = new Color(0.20f, 0.70f, 0.30f);
        public Color Negative { get; set; } = new Color(0.85f, 0.25f, 0.25f);
    }
}
