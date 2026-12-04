using System;

namespace KruChaang.Games
{
    [Serializable]
    public class GameSaveSlot
    {
        public int Version;
        public int MergeRank;
        public string Json;
    }
}
