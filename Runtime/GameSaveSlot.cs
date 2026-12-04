using System;

namespace KruChaang.Games
{
    [Serializable]
    public class GameSaveSlot
    {
        public int Version;
        public long MergeRank;
        public string Json;
    }
}
