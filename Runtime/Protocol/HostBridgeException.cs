using System;

namespace KruChaang.Games
{
    public sealed class HostBridgeException : Exception
    {
        public string Code { get; }

        public HostBridgeException(string code, string message) : base(message)
        {
            Code = code;
        }
    }
}
