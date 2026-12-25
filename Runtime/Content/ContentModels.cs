using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace KruChaang.Games
{
    [Flags]
    public enum SentenceWordModifiers
    {
        None = 0,
        MixFiller = 1,
        Replaceable = 2,
        Gender = 4
    }

    [Preserve]
    public sealed class ContentManifest
    {
        [Preserve] [JsonProperty("contentVersion")] public string ContentVersion { get; set; }
        [Preserve] [JsonProperty("publishedAt")] public string PublishedAt { get; set; }
    }

    [Preserve]
    public sealed class VoicePair
    {
        [Preserve] [JsonProperty("female")] public string Female { get; set; }
        [Preserve] [JsonProperty("male")] public string Male { get; set; }
    }

    [Preserve]
    public sealed class WordMedia
    {
        [Preserve] [JsonProperty("image")] public string Image { get; set; }
        [Preserve] [JsonProperty("sound")] public VoicePair Sound { get; set; }
        [Preserve] [JsonProperty("slow")] public VoicePair Slow { get; set; }
        [Preserve] [JsonProperty("syllables")] public VoicePair Syllables { get; set; }
    }

    [Preserve]
    public sealed class ContentSection
    {
        [Preserve] [JsonProperty("key")] public string Key { get; set; }
        [Preserve] [JsonProperty("name")] public string Name { get; set; }
        [Preserve] [JsonProperty("lessons")] public List<List<string>> Lessons { get; set; } = new List<List<string>>();
    }

    [Preserve]
    public sealed class ContentBooks
    {
        [Preserve] [JsonProperty("vocabulary")] public List<ContentSection> Vocabulary { get; set; } = new List<ContentSection>();
        [Preserve] [JsonProperty("sentences")] public List<ContentSection> Sentences { get; set; } = new List<ContentSection>();
    }

    [Preserve]
    public sealed class ContentWord
    {
        [Preserve] [JsonProperty("key")] public string Key { get; set; }
        [Preserve] [JsonProperty("learnWord")] public string LearnWord { get; set; }
        [Preserve] [JsonProperty("phonetics")] public string Phonetics { get; set; }
        [Preserve] [JsonProperty("translations")] public Dictionary<string, string> Translations { get; set; } = new Dictionary<string, string>();
        [Preserve] [JsonProperty("media")] public WordMedia Media { get; set; }
    }

    [Preserve]
    public sealed class SentenceWord
    {
        [Preserve] [JsonProperty("wordKey")] public string WordKey { get; set; }
        [Preserve] [JsonProperty("displayIndex")] public int DisplayIndex { get; set; }
        [Preserve] [JsonProperty("modifiers")] public SentenceWordModifiers Modifiers { get; set; }
    }

    [Preserve]
    public sealed class ContentSentence
    {
        [Preserve] [JsonProperty("key")] public string Key { get; set; }
        [Preserve] [JsonProperty("translations")] public Dictionary<string, string> Translations { get; set; } = new Dictionary<string, string>();
        [Preserve] [JsonProperty("words")] public List<SentenceWord> Words { get; set; } = new List<SentenceWord>();
    }

    [Preserve]
    public sealed class ContentBase
    {
        [Preserve] [JsonProperty("schema")] public int Schema { get; set; }
        [Preserve] [JsonProperty("contentVersion")] public string ContentVersion { get; set; }
        [Preserve] [JsonProperty("learnLanguage")] public string LearnLanguage { get; set; }
        [Preserve] [JsonProperty("books")] public ContentBooks Books { get; set; } = new ContentBooks();
        [Preserve] [JsonProperty("words")] public List<ContentWord> Words { get; set; } = new List<ContentWord>();
        [Preserve] [JsonProperty("sentences")] public List<ContentSentence> Sentences { get; set; } = new List<ContentSentence>();
    }
}
