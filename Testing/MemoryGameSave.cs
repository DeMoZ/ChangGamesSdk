namespace KruChaang.Games.Testing
{
    public class MemoryGameSave : IGameSave
    {
        private GameSaveSlot _slot;

        public int FlushCount { get; private set; }

        public GameSaveSlot Load() => _slot;

        public void Store(GameSaveSlot slot)
        {
            _slot = slot;
        }

        public void Flush()
        {
            FlushCount++;
        }
    }
}
