using System;

namespace KruChaang.Games
{
    public static class MediaPath
    {
        public static bool IsValid(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            if (path[0] == '/' || path.IndexOf('\\') >= 0)
            {
                return false;
            }

            if (path.Contains("://"))
            {
                return false;
            }

            var colon = path.IndexOf(':');
            if (colon >= 0)
            {
                var slash = path.IndexOf('/');
                if (slash < 0 || colon < slash)
                {
                    return false;
                }
            }

            var segments = path.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length == 0 || segments[i] == "..")
                {
                    return false;
                }
            }

            return true;
        }

        public static void Validate(string path)
        {
            if (!IsValid(path))
            {
                throw new ArgumentException($"Invalid media path: '{path}'.", nameof(path));
            }
        }

        public static string Escape(string path)
        {
            Validate(path);
            var segments = path.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                segments[i] = Uri.EscapeDataString(segments[i]);
            }

            return string.Join("/", segments);
        }
    }
}
