using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace KruChaang.Games
{
    public sealed class UnityWebRequestTransport : IHttpTransport
    {
        private const int RequestTimeoutSeconds = 30;

        public Task<HttpResponse> SendAsync(HttpRequest request)
        {
            var source = new TaskCompletionSource<HttpResponse>();
            var web = new UnityWebRequest(request.Url, request.Method)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = RequestTimeoutSeconds
            };
            if (request.Body != null)
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(request.Body));
            }

            foreach (var header in request.Headers)
            {
                web.SetRequestHeader(header.Key, header.Value);
            }

            var operation = web.SendWebRequest();
            operation.completed += _ =>
            {
                var response = new HttpResponse
                {
                    Status = web.result == UnityWebRequest.Result.ConnectionError ? 0 : (int)web.responseCode,
                    Body = web.downloadHandler?.text
                };
                var headers = web.GetResponseHeaders();
                if (headers != null)
                {
                    foreach (var header in headers)
                    {
                        response.Headers[header.Key] = header.Value;
                    }
                }

                web.Dispose();
                source.TrySetResult(response);
            };
            return source.Task;
        }
    }
}
