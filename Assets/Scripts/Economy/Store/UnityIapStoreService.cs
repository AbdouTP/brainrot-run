// Google Play Billing adapter, based on Unity IAP 4.x (com.unity.purchasing).
// It compiles only when the define BRAINROT_IAP is set, which the assembly
// definition does automatically when Unity IAP 4.x is installed.
// Real payments additionally require ShopConfig.enableRealMoneyPurchases = true
// and products created in Google Play Console with the same ids.
// Receipt validation should be done server-side for production (see README).
#if BRAINROT_IAP
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace BrainrotRun
{
    public class UnityIapStoreService : IStoreService, IDetailedStoreListener
    {
        private IStoreController _controller;
        private IExtensionProvider _extensions;
        private Action<bool> _onReady;
        private Action<PurchaseResult> _pending;

        public bool IsAvailable => _controller != null;

        public void Initialize(IList<ShopProduct> products, Action<bool> onReady)
        {
            _onReady = onReady;
            try
            {
                var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                foreach (var p in products)
                    builder.AddProduct(p.productId, p.kind == ProductKind.Consumable ? ProductType.Consumable : ProductType.NonConsumable);
                UnityPurchasing.Initialize(this, builder);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BrainrotRun] IAP init failed: " + e.Message);
                onReady?.Invoke(false);
            }
        }

        public string GetPrice(string productId)
        {
            var p = _controller != null ? _controller.products.WithID(productId) : null;
            return p != null && p.metadata != null ? p.metadata.localizedPriceString : null;
        }

        public void Purchase(string productId, Action<PurchaseResult> onResult)
        {
            if (_controller == null) { onResult?.Invoke(PurchaseResult.NotAvailable); return; }
            var p = _controller.products.WithID(productId);
            if (p == null || !p.availableToPurchase) { onResult?.Invoke(PurchaseResult.NotAvailable); return; }
            _pending = onResult;
            _controller.InitiatePurchase(p);
        }

        public void RestorePurchases(Action<bool> onDone)
        {
            // Google Play restores non-consumables automatically at initialization
            // (ProcessPurchase is called again for owned items).
            onDone?.Invoke(_controller != null);
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _controller = controller;
            _extensions = extensions;
            _onReady?.Invoke(true);
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogWarning("[BrainrotRun] IAP unavailable: " + error);
            _onReady?.Invoke(false);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogWarning("[BrainrotRun] IAP unavailable: " + error + " " + message);
            _onReady?.Invoke(false);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string id = args.purchasedProduct.definition.id;
            if (_pending != null)
            {
                var cb = _pending;
                _pending = null;
                cb(PurchaseResult.Success);   // StoreManager grants the reward
            }
            else
            {
                StoreManager.GrantById(id);   // restored / deferred purchase
            }
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            var cb = _pending;
            _pending = null;
            cb?.Invoke(failureReason == PurchaseFailureReason.UserCancelled ? PurchaseResult.Cancelled : PurchaseResult.Failed);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            OnPurchaseFailed(product, failureDescription.reason);
        }
    }
}
#endif
