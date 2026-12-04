using System;
using System.Collections.Generic;

namespace KruChaang.Games.Testing
{
    public class FakeEntitlements : IEntitlements
    {
        private readonly FakePlayerContext _player;
        private readonly HashSet<string> _owned = new HashSet<string>();

        public FakeEntitlements(FakePlayerContext player)
        {
            _player = player;
        }

        public bool CanPurchase { get; set; } = true;
        public string PriceText { get; set; } = "175 THB";
        public PurchaseResult ResultToReturn { get; set; } = PurchaseResult.Success;

        public event Action<string> Changed;

        public bool Has(string productId) => _owned.Contains(productId);

        public ProductInfo GetProduct(string productId)
        {
            return new ProductInfo
            {
                Id = productId,
                CanPurchase = CanPurchase,
                NeedsSignIn = _player.IsGuest,
                PriceText = PriceText
            };
        }

        public void Purchase(string productId, Action<PurchaseResult> onDone)
        {
            var result = _player.IsGuest
                ? PurchaseResult.NeedsSignIn
                : !CanPurchase ? PurchaseResult.NotAvailable : ResultToReturn;
            if (result == PurchaseResult.Success)
            {
                Grant(productId);
            }

            onDone?.Invoke(result);
        }

        public void Grant(string productId)
        {
            if (_owned.Add(productId))
            {
                Changed?.Invoke(productId);
            }
        }

        public void Revoke(string productId)
        {
            if (_owned.Remove(productId))
            {
                Changed?.Invoke(productId);
            }
        }
    }
}
