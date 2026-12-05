using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace KruChaang.Games
{
    [Preserve]
    public sealed class BackendPlayer
    {
        [JsonProperty("playerId")] public string PlayerId { get; set; }
        [JsonProperty("env")] public string Env { get; set; }
        [JsonProperty("signInProvider")] public string SignInProvider { get; set; }
    }

    [Preserve]
    public sealed class LogAnswer
    {
        [JsonProperty("utcTime")] public string UtcTime { get; set; }
        [JsonProperty("isCorrect")] public bool IsCorrect { get; set; }
    }

    [Preserve]
    public sealed class ProgressLog
    {
        [JsonProperty("key")] public string Key { get; set; }
        [JsonProperty("mark")] public int Mark { get; set; }
        [JsonProperty("successSequence")] public int SuccessSequence { get; set; }
        [JsonProperty("utcTime")] public string UtcTime { get; set; }
        [JsonProperty("answers")] public List<LogAnswer> Answers { get; set; } = new List<LogAnswer>();
    }

    [Preserve]
    public sealed class ProgressLogs
    {
        [JsonProperty("words")] public List<ProgressLog> Words { get; set; } = new List<ProgressLog>();
        [JsonProperty("sentences")] public List<ProgressLog> Sentences { get; set; } = new List<ProgressLog>();
    }
}
