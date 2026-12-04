using System;

namespace KruChaang.Games.Testing
{
    public class FakeLocalization : IGameLocalization
    {
        private readonly LocalizationTable _table;
        private string _language;

        public FakeLocalization(LocalizationTable table = null, string language = "English")
        {
            _table = table;
            _language = language;
        }

        public event Action Changed;

        public string Get(string key, string fallback)
        {
            return _table != null && _table.TryGet(key, _language, out var text) ? text : fallback;
        }

        public void SetLanguage(string language)
        {
            _language = language;
            RaiseChanged();
        }

        public void RaiseChanged()
        {
            Changed?.Invoke();
        }
    }
}
