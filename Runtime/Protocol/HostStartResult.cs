namespace KruChaang.Games
{
    public sealed class HostStartResult
    {
        public HostMode Mode { get; }
        public LaunchInfo Launch { get; }
        public bool IsHosted => Mode != HostMode.Standalone;

        public HostStartResult(HostMode mode, LaunchInfo launch)
        {
            Mode = mode;
            Launch = launch;
        }
    }
}
