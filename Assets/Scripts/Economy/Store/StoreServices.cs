using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    public enum PurchaseResult { Success, Cancelled, Failed, NotAvailable }

    /// <summary>
    /// Abstraction over a real-money store. The game ships with OfflineStoreService
    /// (no real payments). A Google Play Billing adapter based on Unity IAP is in
    /// UnityIapStoreService.cs and compiles only when Unity IAP 4.x is installed.
    /// Stripe is intentionally NOT used in the client: digital goods sold inside an
    /// Android app must go through Google Play Billing, and secret keys must never
    /// be embedded in an app.
    /// </summary>
    public interface IStoreService
    {
        bool IsAvailable { get; }
        void Initialize(IList<ShopProduct> products, Action<bool> onReady);
        string GetPrice(string productId);
        void Purchase(string productId, Action<PurchaseResult> onResult);
        void RestorePurchases(Action<bool> onDone);
    }

    /// <summary>Default store: no real-money purchases at all.</summary>
    public class OfflineStoreService : IStoreService
    {
        public bool IsAvailable => false;

        public void Initialize(IList<ShopProduct> products, Action<bool> onReady)
        {
            onReady?.Invoke(false);
        }

        public string GetPrice(string productId) => null;

        public void Purchase(string productId, Action<PurchaseResult> onResult)
        {
            onResult?.Invoke(PurchaseResult.NotAvailable);
        }

        public void RestorePurchases(Action<bool> onDone)
        {
            onDone?.Invoke(false);
        }
    }

    /// <summary>Entry point used by the shop UI.</summary>
    public static class StoreManager
    {
        private static IStoreService _service;
        private static bool _ready;

        public static event Action StateChanged;

        public static bool IsAvailable
        {
            get
            {
                var shop = GameDatabase.Instance != null ? GameDatabase.Instance.shop : null;
                return shop != null && shop.enableRealMoneyPurchases && _ready && _service != null && _service.IsAvailable;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _service = null;
            _ready = false;
            StateChanged = null;
        }

        public static void Initialize()
        {
            if (_service != null) return;
            var shop = GameDatabase.Instance != null ? GameDatabase.Instance.shop : null;
#if BRAINROT_IAP
            _service = (shop != null && shop.enableRealMoneyPurchases) ? (IStoreService)new UnityIapStoreService() : new OfflineStoreService();
#else
            _service = new OfflineStoreService();
#endif
            var products = shop != null ? (IList<ShopProduct>)shop.products : new List<ShopProduct>();
            _service.Initialize(products, ok =>
            {
                _ready = ok;
                StateChanged?.Invoke();
            });
        }

        public static string GetPrice(ShopProduct p)
        {
            string price = _service != null ? _service.GetPrice(p.productId) : null;
            return string.IsNullOrEmpty(price) ? p.fallbackPrice : price;
        }

        public static void Purchase(ShopProduct p, Action<PurchaseResult> onResult)
        {
            if (!IsAvailable)
            {
                onResult?.Invoke(PurchaseResult.NotAvailable);
                return;
            }
            _service.Purchase(p.productId, result =>
            {
                if (result == PurchaseResult.Success) Grant(p);
                onResult?.Invoke(result);
            });
        }

        /// <summary>Called for successful purchases (also for restored non-consumables).</summary>
        public static void Grant(ShopProduct p)
        {
            var d = SaveManager.Data;
            if (p.kind == ProductKind.NonConsumable)
            {
                if (d.purchases.Contains(p.productId)) return;
                d.purchases.Add(p.productId);
            }
            if (p.removesAds) d.removeAds = true;
            SaveManager.Save();
            if (p.coins > 0) Economy.AddCoins(p.coins);
            StateChanged?.Invoke();
        }

        public static void GrantById(string productId)
        {
            var shop = GameDatabase.Instance != null ? GameDatabase.Instance.shop : null;
            if (shop == null) return;
            foreach (var p in shop.products)
                if (p.productId == productId) { Grant(p); return; }
        }

        public static bool IsOwned(ShopProduct p) =>
            p.kind == ProductKind.NonConsumable && SaveManager.Data.purchases.Contains(p.productId);

        public static void Restore(Action<bool> onDone)
        {
            if (!IsAvailable) { onDone?.Invoke(false); return; }
            _service.RestorePurchases(onDone);
        }
    }
}
