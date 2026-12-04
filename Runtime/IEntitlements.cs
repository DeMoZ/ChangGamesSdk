using System;

namespace KruChaang.Games
{
    public interface IEntitlements
    {
        bool Has(string productId);
        ProductInfo GetProduct(string productId);
        void Purchase(string productId, Action<PurchaseResult> onDone);
        event Action<string> Changed;
    }
}
