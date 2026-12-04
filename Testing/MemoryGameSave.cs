namespace KruChaang.Games.Testing
{
    public class MemoryGameSave : IGameSave
    {
        private GameSaveSlot _slot;

        public int FlushCount { get; private set; }

        public GameSaveSlot Load() => _slot == null ? new GameSaveSlot() : Copy(_slot);

        public void Store(GameSaveSlot slot)
        {
            _slot = slot == null ? null : Copy(slot);
        }

        private static GameSaveSlot Copy(GameSaveSlot slot)
        {
            return new GameSaveSlot { Version = slot.Version, MergeRank = slot.MergeRank, Json = slot.Json };
        }

        public void Flush()
        {
            FlushCount++;
        }
    }
}
