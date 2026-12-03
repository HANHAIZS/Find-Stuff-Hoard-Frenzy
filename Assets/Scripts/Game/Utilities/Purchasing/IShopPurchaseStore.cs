using System;
namespace ClutterHunt
{
    public sealed class ShopStoreTransaction
    {
        public string Sku,TransactionId;
        public bool IsCurrentPurchase;
    }
    public interface IShopPurchaseStore : QFramework.IUtility
    {
        event Action<ShopStoreTransaction> Pending;
        event Action<string,bool> Failed;
        event Action ProductsUpdated;
        void Purchase(string sku);
        void Confirm(string transactionId);
        string Price(string sku);
    }
}
