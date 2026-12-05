using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace KruChaang.Games
{
    [Preserve]
    public sealed class BackendPlayer
    {
        [Preserve] [JsonProperty("playerId")] public string PlayerId { get; set; }
        [Preserve] [JsonProperty("env")] public string Env { get; set; }
        [Preserve] [JsonProperty("signInProvider")] public string SignInProvider { get; set; }
    }

    [Preserve]
    public sealed class LogAnswer
    {
        [Preserve] [JsonProperty("utcTime")] public string UtcTime { get; set; }
        [Preserve] [JsonProperty("isCorrect")] public bool IsCorrect { get; set; }
    }

    [Preserve]
    public sealed class ProgressLog
    {
        [Preserve] [JsonProperty("key")] public string Key { get; set; }
        [Preserve] [JsonProperty("mark")] public int Mark { get; set; }
        [Preserve] [JsonProperty("successSequence")] public int SuccessSequence { get; set; }
        [Preserve] [JsonProperty("utcTime")] public string UtcTime { get; set; }
        [Preserve] [JsonProperty("answers")] public List<LogAnswer> Answers { get; set; } = new List<LogAnswer>();
    }

    [Preserve]
    public sealed class ProgressLogs
    {
        [Preserve] [JsonProperty("words")] public List<ProgressLog> Words { get; set; } = new List<ProgressLog>();
        [Preserve] [JsonProperty("sentences")] public List<ProgressLog> Sentences { get; set; } = new List<ProgressLog>();
    }
}
