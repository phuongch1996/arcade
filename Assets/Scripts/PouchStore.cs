using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace PocketArcade
{
    internal sealed class PouchStore : IDisposable
    {
        internal const string NoAds = "playpouch_noads_300", Gold = "playpouch_gold_1000";
        private readonly ArcadeWallet wallet;
        private readonly Action changed;
        private StoreController controller;
        private bool synced, restoring, connecting;
        private string buying;
        private float retryAt;
        internal string Status { get; private set; } = "";
        internal bool Ready => synced && !restoring && buying == null;

        internal PouchStore(ArcadeWallet wallet, Action changed)
        {
            this.wallet = wallet;
            this.changed = changed;
        }

        internal async void Connect()
        {
            if (connecting || synced || Time.realtimeSinceStartup < retryAt) return;
            connecting = true;
            try
            {
                if (controller == null)
                {
                    controller = UnityIAPServices.StoreController();
                    controller.ProcessPendingOrdersOnPurchasesFetched(false);
                    controller.OnStoreConnected += Connected;
                    controller.OnStoreDisconnected += Disconnected;
                    controller.OnProductsFetched += Products;
                    controller.OnProductsFetchFailed += ProductError;
                    controller.OnPurchasesFetched += OrdersFetched;
                    controller.OnPurchasesFetchFailed += SyncError;
                    controller.OnPurchasePending += Pending;
                    controller.OnPurchaseFailed += Failed;
                    controller.OnPurchaseDeferred += Deferred;
                    controller.OnPurchaseConfirmed += Confirmed;
                }
                Status = "Connecting to the store...";
                if (controller.GetConnectionState() == ConnectionState.Connected) Connected();
                else await controller.Connect();
            }
            catch (Exception e) { Debug.LogWarning(e.Message); Unavailable(); }
        }

        private void Connected()
        {
            connecting = true;
            controller.FetchProductsWithNoRetries(new List<ProductDefinition> {
                new(NoAds, ProductType.NonConsumable), new(Gold, ProductType.Consumable)
            });
        }

        private void Products(List<Product> products) => controller.FetchPurchases();
        private void Disconnected(StoreConnectionFailureDescription error) => Unavailable();
        private void ProductError(ProductFetchFailed error) => Unavailable();
        private void SyncError(PurchasesFetchFailureDescription error) => Unavailable();

        private void Unavailable()
        {
            connecting = synced = restoring = false;
            retryAt = Time.realtimeSinceStartup + 30;
            Finish("Store unavailable. Retrying shortly.");
        }

        private void Finish(string message)
        {
            buying = null;
            Status = message;
            if (controller != null) changed();
        }

        private static string Id(Order order) => order.CartOrdered.Items().FirstOrDefault()?.Product?.definition.id;

        private void OrdersFetched(Orders orders)
        {
            bool wasRestoring = restoring;
            connecting = restoring = false;
            synced = true;
            if (orders.ConfirmedOrders.Any(o => Id(o) == NoAds))
                wallet.DeliverPurchase(NoAds, null, true);
            Status = "";
            foreach (var order in orders.PendingOrders) Pending(order);
            if (wasRestoring) Status = wallet.NoAds ? "No Ads restored." : "No purchases to restore.";
            changed();
        }

        private void Pending(PendingOrder order)
        {
            var id = Id(order);
            var tx = order.Info.TransactionID;
            var original = order.Info.Apple?.OriginalTransactionID;
            bool restored = id == NoAds && (restoring || (!string.IsNullOrEmpty(original) && original != tx));
            if (!wallet.DeliverPurchase(id, tx, restored))
            {
                Finish("Could not verify the order. Please try again.");
                return;
            }
            // Redelivery after an interrupted confirmation is safe, even with a full wallet.
            controller.ConfirmPurchase(order);
            if (buying == null || buying == id)
                Finish(id == Gold ? "1,000 Gold added!" : restored ? "No Ads restored." : "No Ads activated!");
            else changed();
        }

        private void Failed(FailedOrder order) => Finish(order.FailureReason == PurchaseFailureReason.UserCancelled
            ? "Purchase cancelled." : "Purchase failed. Please try again.");
        private void Deferred(DeferredOrder order) => Finish("Waiting for payment approval.");
        private void Confirmed(Order order)
        {
            if (order is FailedOrder) Finish("Delivered. Store confirmation pending.");
        }

        internal string Price(string id) => controller?.GetProductById(id)?.metadata?.localizedPriceString;
        internal bool CanBuy(string id) => Ready && (id == Gold || (id == NoAds && !wallet.NoAds)) &&
            controller.GetProductById(id)?.availableToPurchase == true && !string.IsNullOrEmpty(Price(id));

        internal void Buy(string id)
        {
            if (!CanBuy(id)) return;
            buying = id;
            Status = "Waiting for payment...";
            changed();
            try { controller.PurchaseProduct(id); }
            catch (Exception e) { Debug.LogWarning(e.Message); Unavailable(); }
        }

        internal void Restore()
        {
            if (!Ready) return;
            restoring = true;
            Status = "Checking the App Store...";
            changed();
            try
            {
                controller.RestoreTransactions((success, _) => {
                    // Unity IAP fetches orders after a successful restore.
                    if (controller == null || success) return;
                    restoring = false;
                    Finish("Could not restore purchases. Try again.");
                });
            }
            catch (Exception e) { Debug.LogWarning(e.Message); Unavailable(); }
        }

        public void Dispose()
        {
            if (controller == null) return;
            controller.OnStoreConnected -= Connected;
            controller.OnStoreDisconnected -= Disconnected;
            controller.OnProductsFetched -= Products;
            controller.OnProductsFetchFailed -= ProductError;
            controller.OnPurchasesFetched -= OrdersFetched;
            controller.OnPurchasesFetchFailed -= SyncError;
            controller.OnPurchasePending -= Pending;
            controller.OnPurchaseFailed -= Failed;
            controller.OnPurchaseDeferred -= Deferred;
            controller.OnPurchaseConfirmed -= Confirmed;
            controller = null;
        }
    }
}
