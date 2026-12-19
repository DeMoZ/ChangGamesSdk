using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace KruChaang.Games
{
    public sealed class ContentClient
    {
        public const int SupportedSchema = 1;
        private static readonly JsonSerializerSettings NoDateParseSettings = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None };

        private readonly string contentUrl;
        private readonly IHttpTransport http;
        private readonly IAudioClipLoader audioLoader;
        private readonly Dictionary<string, ContentBase> baseCache = new Dictionary<string, ContentBase>(StringComparer.Ordinal);
        private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private string activeVersion;

        public ContentClient(string contentUrl, IHttpTransport http = null, IAudioClipLoader audioLoader = null)
        {
            this.contentUrl = contentUrl.EndsWith("/", StringComparison.Ordinal) ? contentUrl : $"{contentUrl}/";
            this.http = http ?? new UnityWebRequestTransport();
            this.audioLoader = audioLoader ?? new UnityAudioClipLoader();
        }

        public async Task<ContentManifest> GetManifestAsync()
        {
            var response = await SendGetAsync($"{contentUrl}manifest.json");
            var manifest = Deserialize<ContentManifest>(response);
            if (string.IsNullOrEmpty(manifest.ContentVersion))
            {
                throw new InvalidOperationException("Content manifest is missing contentVersion.");
            }

            activeVersion = manifest.ContentVersion;
            return manifest;
        }

        public async Task<ContentBase> GetBaseAsync()
        {
            var manifest = await GetManifestAsync();
            if (baseCache.TryGetValue(manifest.ContentVersion, out var cached))
            {
                return cached;
            }

            var url = $"{contentUrl}{Uri.EscapeDataString(manifest.ContentVersion)}/base.json";
            var response = await SendGetAsync(url);
            var contentBase = Deserialize<ContentBase>(response);
            if (contentBase.Schema != SupportedSchema)
            {
                throw new InvalidOperationException($"Unsupported content base schema: {contentBase.Schema}.");
            }

            baseCache[manifest.ContentVersion] = contentBase;
            return contentBase;
        }

        public async Task<AudioClip> LoadSoundAsync(string mediaPath)
        {
            MediaPath.Validate(mediaPath);
            var version = activeVersion;
            if (string.IsNullOrEmpty(version))
            {
                var manifest = await GetManifestAsync();
                version = manifest.ContentVersion;
            }

            var url = BuildMediaUrl(version, mediaPath);
            if (clipCache.TryGetValue(url, out var cached))
            {
                return cached;
            }

            var clip = await audioLoader.LoadAsync(url);
            clipCache[url] = clip;
            return clip;
        }

        public void Release(string mediaPath)
        {
            if (string.IsNullOrEmpty(activeVersion) || !MediaPath.IsValid(mediaPath))
            {
                return;
            }

            var url = BuildMediaUrl(activeVersion, mediaPath);
            if (clipCache.TryGetValue(url, out var clip))
            {
                clipCache.Remove(url);
                DestroyClip(clip);
            }
        }

        public void ReleaseAll()
        {
            foreach (var clip in clipCache.Values)
            {
                DestroyClip(clip);
            }

            clipCache.Clear();
        }

        private string BuildMediaUrl(string version, string mediaPath)
        {
            return $"{contentUrl}{Uri.EscapeDataString(version)}/{MediaPath.Escape(mediaPath)}";
        }

        private async Task<HttpResponse> SendGetAsync(string url)
        {
            var request = new HttpRequest { Method = "GET", Url = url };
            request.Headers["Accept"] = "application/json";
            var response = await http.SendAsync(request);
            if (response.Status < 200 || response.Status > 299)
            {
                throw new InvalidOperationException($"Content request failed with HTTP {response.Status} for {url}.");
            }

            return response;
        }

        private static T Deserialize<T>(HttpResponse response) where T : class, new()
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(response.Body, NoDateParseSettings) ?? new T();
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Invalid content JSON: {ex.Message}", ex);
            }
        }

        private static void DestroyClip(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(clip);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }
    }
}
