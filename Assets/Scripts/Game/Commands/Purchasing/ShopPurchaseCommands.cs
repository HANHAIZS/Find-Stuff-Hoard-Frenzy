using QFramework;
namespace ClutterHunt
{
    public sealed class BuyShopCoinsCommand:AbstractCommand<bool>
    {
        private readonly string sku;
        public BuyShopCoinsCommand(string sku){this.sku=sku;}
        protected override bool OnExecute(){var system=this.GetSystem<ShopPurchaseSystem>();return system.Purchase(sku);}
    }
    public sealed class ProcessShopTransactionCommand:AbstractCommand
    {
        private readonly ShopStoreTransaction transaction;
        public ProcessShopTransactionCommand(ShopStoreTransaction transaction){this.transaction=transaction;}
        protected override void OnExecute(){var system=this.GetSystem<ShopPurchaseSystem>();system.Process(transaction);}
    }
    public sealed class ShopPurchaseFailedCommand:AbstractCommand
    {
        private readonly string message;private readonly bool cancelled;
        public ShopPurchaseFailedCommand(string message,bool cancelled=false){this.message=message;this.cancelled=cancelled;}
        protected override void OnExecute(){var system=this.GetSystem<ShopPurchaseSystem>();system.Fail(message,cancelled);}
    }
    public sealed class DismissShopPurchaseFailureCommand:AbstractCommand
    {protected override void OnExecute(){var model=this.GetModel<ShopPurchaseModel>();model.Failure.Value=null;}}
    public sealed class ShopProductsUpdatedCommand:AbstractCommand
    {protected override void OnExecute(){var model=this.GetModel<ShopPurchaseModel>();model.ProductRevision.Value++;}}
}
