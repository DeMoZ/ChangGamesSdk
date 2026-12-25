using System;

namespace KruChaang.Games
{
    public sealed class BackendException : Exception
    {
        public int Status { get; }
        public string Code { get; }
        public bool IsUnauthorized => Status == 401;

        public BackendException(int status, string code, string message) : base(message)
        {
            Status = status;
            Code = code;
        }
    }
}
