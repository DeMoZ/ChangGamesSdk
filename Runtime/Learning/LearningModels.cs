using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace KruChaang.Games
{
    public enum LearningQuestionKind
    {
        Demonstration,
        SelectWord,
        MatchWords,
        SentenceSelectWord
    }

    [Preserve]
    public sealed class MarkUpdateResult
    {
        [Preserve] [JsonProperty("mark")] public int Mark { get; set; }
        [Preserve] [JsonProperty("successSequence")] public int SuccessSequence { get; set; }
    }

    [Preserve]
    public sealed class SentenceCheckWord
    {
        [Preserve] [JsonProperty("key")] public string Key { get; set; }
        [Preserve] [JsonProperty("learnWord")] public string LearnWord { get; set; }
    }

    [Preserve]
    public sealed class SentenceCheckResult
    {
        [Preserve] [JsonProperty("isCorrect")] public bool IsCorrect { get; set; }
        [Preserve] [JsonProperty("wrongWordKeys")] public List<string> WrongWordKeys { get; set; } = new List<string>();
    }
}
