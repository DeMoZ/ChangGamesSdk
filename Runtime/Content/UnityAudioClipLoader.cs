using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace KruChaang.Games
{
    public sealed class UnityAudioClipLoader : IAudioClipLoader
    {
        private const int RequestTimeoutSeconds = 30;

        public Task<AudioClip> LoadAsync(string url)
        {
            var source = new TaskCompletionSource<AudioClip>();
            var request = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG);
            request.timeout = RequestTimeoutSeconds;
            var operation = request.SendWebRequest();
            operation.completed += _ =>
            {
                if (request.result != UnityWebRequest.Result.Success)
                {
                    var error = request.error;
                    var status = request.responseCode;
                    request.Dispose();
                    source.TrySetException(new InvalidOperationException($"Failed to load audio ({status}): {error}"));
                    return;
                }

                var clip = DownloadHandlerAudioClip.GetContent(request);
                request.Dispose();
                source.TrySetResult(clip);
            };
            return source.Task;
        }
    }
}
