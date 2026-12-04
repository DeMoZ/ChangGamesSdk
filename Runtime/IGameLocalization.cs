using System;

namespace KruChaang.Games
{
    public interface IGameLocalization
    {
        string Get(string key, string fallback);
        event Action Changed;
    }
}
