namespace KruChaang.Games
{
    public interface IGameSave
    {
        GameSaveSlot Load();
        void Store(GameSaveSlot slot);
        void Flush();
    }
}
