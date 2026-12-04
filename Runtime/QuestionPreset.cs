using System;

namespace KruChaang.Games
{
    public enum QuestionKind
    {
        SelectWord,
        BuildSentence
    }

    public enum PromptMode
    {
        LearnWord,
        Translation,
        SoundOnly
    }

    [Serializable]
    public struct QuestionPreset : IEquatable<QuestionPreset>
    {
        public QuestionKind Kind;
        public PromptMode Prompt;
        public int Options;
        public int WordsToPlace;
        public int ExtraWords;
        public bool ShowTransliteration;
        public bool ShowTranslation;

        public bool Equals(QuestionPreset other)
        {
            return Kind == other.Kind
                && Prompt == other.Prompt
                && Options == other.Options
                && WordsToPlace == other.WordsToPlace
                && ExtraWords == other.ExtraWords
                && ShowTransliteration == other.ShowTransliteration
                && ShowTranslation == other.ShowTranslation;
        }

        public override bool Equals(object obj) => obj is QuestionPreset other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(Kind, Prompt, Options, WordsToPlace, ExtraWords, ShowTransliteration, ShowTranslation);
        }
    }
}
