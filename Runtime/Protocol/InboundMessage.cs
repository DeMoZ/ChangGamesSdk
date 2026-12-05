namespace KruChaang.Games
{
    public sealed class InboundMessage
    {
        public string Data { get; }
        public string Origin { get; }
        public bool FromParent { get; }
        public HostChannel Channel { get; }

        public InboundMessage(string data, string origin, bool fromParent, HostChannel channel)
        {
            Data = data;
            Origin = origin;
            FromParent = fromParent;
            Channel = channel;
        }
    }
}
