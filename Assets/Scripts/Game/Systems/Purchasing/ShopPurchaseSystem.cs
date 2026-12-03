using System;
using QFramework;
namespace ClutterHunt
{
    public sealed class ShopPurchaseSystem:AbstractSystem
    {
        private ShopPurchaseModel model;private MenuModel menu;private WalletSystem wallet;private IShopPurchaseStore store;
        private string activeSku,failedTransaction;
        protected override void OnInit()
        {
            model=this.GetModel<ShopPurchaseModel>();menu=this.GetModel<MenuModel>();wallet=this.GetSystem<WalletSystem>();store=this.GetUtility<IShopPurchaseStore>();
            var app=((IBelongToArchitecture)this).GetArchitecture();
            store.Pending+=transaction=>app.SendCommand(new ProcessShopTransactionCommand(transaction));
            store.Failed+=(message,cancelled)=>app.SendCommand(new ShopPurchaseFailedCommand(message,cancelled));
            store.ProductsUpdated+=()=>app.SendCommand(new ShopProductsUpdatedCommand());
        }
        internal bool Purchase(string sku)
        {
            if(ShopProductCatalog.Coins(sku)==0||model.Busy.Value||menu.Selected.Value!=MenuTab.Shop||menu.Loading.Value||menu.SettingsOpen.Value||menu.LevelQuitOpen.Value||menu.ShopPurchaseOpen.Value||menu.EnergyShortageOpen.Value)return false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(menu.DeveloperKeyboardBlocked)return false;
#endif
            if(!wallet.CanStartStorePurchase(ShopProductCatalog.Coins(sku)))
            {model.Failure.Value="Your wallet cannot accept this purchase. Please try again.";return false;}
            activeSku=sku;model.Failure.Value=null;model.Busy.Value=true;
            try{store.Purchase(sku);}catch(Exception){Fail("The store is unavailable. Please try again.",false);}
            return true;
        }
        internal void Process(ShopStoreTransaction transaction)
        {
            if(transaction==null||ShopProductCatalog.Coins(transaction.Sku)==0||string.IsNullOrWhiteSpace(transaction.TransactionId))
            {Fail("Purchase could not be verified. Please try again.",false);return;}
            if(!wallet.TryGrantStoreCoins(transaction.TransactionId,ShopProductCatalog.Coins(transaction.Sku)))
            {failedTransaction=transaction.TransactionId;Fail("Your purchase could not be saved. Please try again.",false);return;}
            if(failedTransaction==transaction.TransactionId){failedTransaction=null;model.Failure.Value=null;}
            // Settlement is already durable; redelivery after a confirm error cannot grant twice.
            try{store.Confirm(transaction.TransactionId);}catch(Exception){ }
            if(transaction.IsCurrentPurchase&&transaction.Sku==activeSku){activeSku=null;model.Busy.Value=false;model.Failure.Value=null;}
        }
        internal void Fail(string message,bool cancelled)
        {activeSku=null;model.Busy.Value=false;model.Failure.Value=cancelled?null:(string.IsNullOrEmpty(message)?"Purchase failed. Please try again.":message);}
    }
}
