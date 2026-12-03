using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.Purchasing;
namespace ClutterHunt
{
    // Lazy, architecture-owned bridge. Native confirmation is asynchronous and does not own rewards.
    public sealed class UnityShopPurchaseStore:IShopPurchaseStore
    {
        public event Action<ShopStoreTransaction> Pending;
        public event Action<string,bool> Failed;
        public event Action ProductsUpdated;
        private sealed class PendingEntry { public PendingOrder Order;public bool Settled;public int Attempts; }
        private StoreController controller;
        private Action<PendingOrder> confirmOrder;
        private readonly Dictionary<string,PendingEntry> pending=new Dictionary<string,PendingEntry>();
        private readonly Dictionary<string,string> prices=new Dictionary<string,string>();
        private string requested;
        private bool ready,issued,recovering;
        private int generation;
        public string Price(string sku)=>prices.TryGetValue(sku,out var price)?price:null;
        public void Purchase(string sku)
        {
            if(ShopProductCatalog.Coins(sku)==0){Failure("Unknown product.",false);return;}
            requested=sku;issued=false;generation++;
#if UNITY_IOS && !UNITY_EDITOR
            Timeout(generation);
            if(ready)RecoverKnownOrders();else Initialize(generation);
#else
            // Editor clicks never grant simulated coins through Unity's FakeStore.
            Failure("The App Store is unavailable here. Please try on your iPhone.",false);
#endif
        }
        private async void Initialize(int attempt)
        {
            try
            {
                if(controller==null)
                {
                    controller=UnityIAPServices.StoreController();confirmOrder=controller.ConfirmPurchase;
                    controller.ProcessPendingOrdersOnPurchasesFetched(false);
                    controller.OnPurchasePending+=order=>Receive(order,true);
                    controller.OnPurchaseConfirmed+=HandleConfirmed;
                    controller.OnPurchaseFailed+=order=>{if(requested!=null)Failure("Purchase failed. Please try again.",order.FailureReason==PurchaseFailureReason.UserCancelled);};
                    controller.OnPurchaseDeferred+=_=>{if(requested!=null)Failure(null,true);};
                    controller.OnStoreDisconnected+=_=>HandleDisconnect();
                    controller.OnProductsFetchFailed+=HandleProductsFetchFailure;
                    controller.OnPurchasesFetchFailed+=_=>HandleRestoreFailure();
                    controller.OnProductsFetched+=OnProducts;
                    controller.OnPurchasesFetched+=orders=>
                    {
                        // Successful restoration, not merely product retrieval, authorizes a new charge.
                        foreach(var order in orders.PendingOrders)Receive(order,false);
                        ready=true;CompleteRecovery();
                    };
                }
                await controller.Connect();
                if(attempt!=generation||requested==null)return;
                controller.FetchProductsWithNoRetries(ShopProductCatalog.Skus.Select(sku=>new ProductDefinition(sku,ProductType.Consumable)).ToList());
            }
            catch(Exception){if(attempt==generation)HandleRestoreFailure();}
        }
        private void HandleProductsFetchFailure(ProductFetchFailed failure)
        {
            if(requested==null)return;
            // IAP emits success and then failure when only part of the catalog is available.
            // Missing unrelated SKUs must not abandon the selected purchase or order recovery.
            if(failure?.FailedFetchProducts==null||failure.FailedFetchProducts.Count==0||
                failure.FailedFetchProducts.Any(product=>product.id==requested))HandleRestoreFailure();
        }
        private void HandleDisconnect()
        {ready=false;if(requested!=null)Failure("The store is unavailable. Please try again.",false);}
        private void HandleRestoreFailure()
        {ready=false;if(requested!=null)Failure("Purchases could not be loaded. Please try again.",false);}
        private async void Timeout(int attempt)
        {
            await Task.Delay(25000);
            if(attempt==generation&&requested!=null&&!issued)Failure("The store did not respond. Please try again.",false);
        }
        private void OnProducts(List<Product> products)
        {
            foreach(var product in products)
                if(ShopProductCatalog.Coins(product.definition.id)>0)prices[product.definition.id]=product.metadata.localizedPriceString;
            ProductsUpdated?.Invoke();controller.FetchPurchases();
        }
        private void RecoverKnownOrders()
        {
            // Retry every unfinished order, including other SKUs, before accepting another payment.
            recovering=true;
            try{foreach(var entry in pending.Values.ToArray())Receive(entry.Order,false);}
            finally{recovering=false;}
            CompleteRecovery();
        }
        private void CompleteRecovery()
        {
            if(requested==null||issued||!ready||recovering)return;
            if(pending.Values.Any(entry=>!entry.Settled))
            {Failure("A previous purchase could not be saved. Please try again.",false);return;}
            if(pending.Count==0)BeginPurchase(); // Otherwise wait for the native confirmation callbacks.
        }
        private void BeginPurchase()
        {
            if(requested==null)return;
            var product=controller.GetProducts().FirstOrDefault(p=>p.definition.id==requested&&p.availableToPurchase);
            if(product==null){Failure("This product is unavailable. Please try again.",false);return;}
            issued=true;
            try{controller.PurchaseProduct(product);}catch(Exception){Failure("Purchase could not start. Please try again.",false);}
        }
        private void Receive(PendingOrder order,bool current)
        {
            var items=order.CartOrdered.Items().ToArray();
            if(items.Length!=1||items[0].Quantity!=1||ShopProductCatalog.Coins(items[0].Product.definition.id)==0||
                string.IsNullOrEmpty(order.Info.TransactionID)||string.IsNullOrEmpty(order.Info.Receipt))
            {if(current&&requested!=null)Failure("Purchase could not be verified. Please try again.",false);return;}
            if(!pending.TryGetValue(order.Info.TransactionID,out var entry))
            {entry=new PendingEntry();pending.Add(order.Info.TransactionID,entry);}
            entry.Order=order;
            var attempt=generation;
            var isCurrent=current&&issued&&requested==items[0].Product.definition.id;
            Pending?.Invoke(new ShopStoreTransaction{Sku=items[0].Product.definition.id,TransactionId=order.Info.TransactionID,IsCurrentPurchase=isCurrent});
            // Confirm() means the wallet is durable, even if native acknowledgment arrives later.
            if(isCurrent&&entry.Settled&&attempt==generation){requested=null;issued=false;generation++;}
        }
        public void Confirm(string transactionId)
        {
            if(!pending.TryGetValue(transactionId,out var entry))return;
            entry.Settled=true;entry.Attempts++;
            confirmOrder(entry.Order);
        }
        private void HandleConfirmed(Order order)
        {
            var transaction=order.Info.TransactionID;
            if(string.IsNullOrEmpty(transaction)||!pending.TryGetValue(transaction,out var entry))return;
            if(order is FailedOrder failed)
            {
                // StoreKit2 reports an already-finished consumable as DuplicateTransaction.
                if(entry.Settled&&failed.FailureReason==PurchaseFailureReason.DuplicateTransaction)
                {pending.Remove(transaction);CompleteRecovery();return;}
                if(entry.Settled&&entry.Attempts<2)RetryConfirmation(transaction,entry);
                return;
            }
            pending.Remove(transaction);CompleteRecovery();
        }
        private async void RetryConfirmation(string transaction,PendingEntry entry)
        {
            await Task.Delay(1500);
            if(!pending.TryGetValue(transaction,out var current)||current!=entry)return;
            try{Confirm(transaction);}catch(Exception){ } // Keep it pending for the next explicit retry/reconnect.
        }
        private void Failure(string message,bool cancelled)
        {requested=null;issued=false;generation++;Failed?.Invoke(message,cancelled);}
    }
}
