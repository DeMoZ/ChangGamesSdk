namespace KruChaang.Games
{
    public sealed class PurchaseOutcome
    {
        public PurchaseResult Result { get; }
        public bool IsOwned { get; }

        public PurchaseOutcome(PurchaseResult result, bool isOwned)
        {
            Result = result;
            IsOwned = isOwned;
        }
    }
}
