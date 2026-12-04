using UnityEngine;

namespace KruChaang.Games
{
    [CreateAssetMenu(menuName = "KruChaang/Minigame Definition", fileName = "MinigameDefinition")]
    public class MinigameDefinition : ScriptableObject
    {
        public string Id;
        public string TitleKey;
        public string TitleFallback;
        public string DescriptionKey;
        public string DescriptionFallback;
        public Sprite Icon;
        public TextAsset Localization;
        public string EntryAddress;
        public bool RequiresPlayedWords;
    }
}
