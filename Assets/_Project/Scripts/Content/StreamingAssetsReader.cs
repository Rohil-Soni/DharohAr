using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace DharohAR.Content
{
    /// <summary>
    /// Reads files bundled in StreamingAssets. Always goes through UnityWebRequest:
    /// on Android the folder is inside the APK and System.IO cannot see it.
    /// </summary>
    public static class StreamingAssetsReader
    {
        /// <summary>URI of a path relative to StreamingAssets (forward slashes).</summary>
        public static Uri ToUri(string relativePath)
        {
            var root = Application.streamingAssetsPath.Replace('\\', '/');
            var full = root.TrimEnd('/') + "/" + relativePath.TrimStart('/');
            return full.Contains("://") ? new Uri(full) : new Uri("file://" + (full.StartsWith("/") ? "" : "/") + full);
        }

        public static async Task<string> ReadTextAsync(Uri uri, CancellationToken ct = default)
        {
            using var request = UnityWebRequest.Get(uri);
            await Send(request, ct);
            return request.downloadHandler.text;
        }

        public static async Task<byte[]> ReadBytesAsync(Uri uri, CancellationToken ct = default)
        {
            using var request = UnityWebRequest.Get(uri);
            await Send(request, ct);
            return request.downloadHandler.data;
        }

        /// <summary>Loads an MP3 (or other) clip. Works for StreamingAssets, cache files and URLs.</summary>
        public static async Task<AudioClip> ReadAudioClipAsync(Uri uri, AudioType type = AudioType.MPEG, CancellationToken ct = default)
        {
            using var request = UnityWebRequestMultimedia.GetAudioClip(uri, type);
            await Send(request, ct);
            return DownloadHandlerAudioClip.GetContent(request);
        }

        static Task Send(UnityWebRequest request, CancellationToken ct)
        {
            var tcs = new TaskCompletionSource<bool>();
            var registration = ct.Register(() =>
            {
                request.Abort();
                tcs.TrySetCanceled();
            });
            request.SendWebRequest().completed += _ =>
            {
                registration.Dispose();
                if (ct.IsCancellationRequested) tcs.TrySetCanceled();
                else if (request.result != UnityWebRequest.Result.Success)
                    tcs.TrySetException(new System.IO.IOException($"{request.url}: {request.error}"));
                else tcs.TrySetResult(true);
            };
            return tcs.Task;
        }
    }
}
