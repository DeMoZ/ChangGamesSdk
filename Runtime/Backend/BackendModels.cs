using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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

    [Preserve]
    public sealed class GameSave
    {
        [Preserve] public int Revision { get; set; }
        [Preserve] public string DataJson { get; set; }
    }

    public enum SaveStatus
    {
        Saved,
        Conflict
    }

    [Preserve]
    public sealed class SaveResult
    {
        [Preserve] public SaveStatus Status { get; set; }
        [Preserve] public int Revision { get; set; }
        [Preserve] public GameSave Current { get; set; }
        public bool IsConflict => Status == SaveStatus.Conflict;
    }

    [Preserve]
    internal sealed class GameSaveWire
    {
        [Preserve] [JsonProperty("revision")] public int Revision { get; set; }
        [Preserve] [JsonProperty("data")] public JRaw Data { get; set; }
    }

    [Preserve]
    internal sealed class PutSaveRequestWire
    {
        [Preserve] [JsonProperty("baseRevision")] public int BaseRevision { get; set; }
        [Preserve] [JsonProperty("data")] public JRaw Data { get; set; }
    }

    [Preserve]
    internal sealed class PutSaveResponseWire
    {
        [Preserve] [JsonProperty("revision")] public int Revision { get; set; }
    }

    [Preserve]
    internal sealed class SaveConflictWire
    {
        [Preserve] [JsonProperty("current")] public GameSaveWire Current { get; set; }
    }

    [Preserve]
    internal sealed class EntitlementsWire
    {
        [Preserve] [JsonProperty("owned")] public List<string> Owned { get; set; }
    }
}
