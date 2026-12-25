using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("KruChaang.Games.Sdk.Tests")]
[assembly: InternalsVisibleTo("KruChaang.Games.Sdk.Testing")]

namespace KruChaang.Games
{
    public static class SdkInfo
    {
        public const int Major = 1;
        public const int Minor = 0;
        public const int Protocol = 1;
    }
}
