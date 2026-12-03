using System;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private RectTransform coinOffers;
        [SerializeField] private Button[] coinOfferButtons;
        [SerializeField] private ScrollRect shopScroll;
        [SerializeField] private Button starterBundleButton;
        [SerializeField] private Button smallBundleButton;
        private Vector2 lastShopSize;
        private ShopPurchaseModel purchaseModel;
        private IShopPurchaseStore purchaseStore;
        private void BindShop()
        {
            if(coinOffers==null||coinOfferButtons==null||coinOfferButtons.Length!=6||shopScroll==null||starterBundleButton==null||smallBundleButton==null)
                throw new InvalidOperationException("Shop offer bindings are incomplete.");
            purchaseModel=this.GetModel<ShopPurchaseModel>();purchaseStore=this.GetUtility<IShopPurchaseStore>();
            for(var i=0;i<coinOfferButtons.Length;i++)
            {
                var sku=ShopProductCatalog.Skus[i];
                coinOfferButtons[i].onClick.AddListener(()=>this.SendCommand<bool>(new BuyShopCoinsCommand(sku)));
            }
            subscriptions.Add(purchaseModel.Busy.Register(_=>RenderShopPurchases()));
            subscriptions.Add(purchaseModel.Failure.Register(_=>RenderShopFailure()));
            subscriptions.Add(purchaseModel.ProductRevision.Register(_=>RenderShopPurchases()));
            subscriptions.Add(model.Selected.Register(_=>RenderShopFailure()));
            subscriptions.Add(model.SettingsOpen.Register(open=>{if(!open)RenderShopFailure();}));
            subscriptions.Add(model.EnergyShortageOpen.Register(open=>{if(!open)RenderShopFailure();}));
            subscriptions.Add(model.Loading.Register(loading=>{if(!loading)RenderShopFailure();}));
            RenderShopPurchases();RenderShopFailure();
            subscriptions.Add(model.ShopPurchaseOpen.Register(_=>ApplyMenuInput()));
            RefreshShopLayout();
        }
        private void RenderShopPurchases()
        {
            for(var i=0;i<coinOfferButtons.Length;i++)
            {
                coinOfferButtons[i].interactable=!purchaseModel.Busy.Value;
                var price=purchaseStore.Price(ShopProductCatalog.Skus[i]);
                var caption=coinOfferButtons[i].transform.Find("Price")?.GetComponent<Text>();
                if(caption!=null&&!string.IsNullOrEmpty(price))caption.text=price;
            }
        }
        private void RenderShopFailure()
        {
            if(!string.IsNullOrEmpty(purchaseModel.Failure.Value)&&model.Selected.Value==MenuTab.Shop)
                ShowShopPurchasePopup();
        }
        private void RefreshShopLayout()
        {
            if(shopScroll==null||safeArea==null)return;
            var size=safeArea.rect.size;if(size==lastShopSize)return;lastShopSize=size;
            // Keep every offer legible: adapt to width and scroll vertically instead of shrinking the entire store.
            var scale=Mathf.Min(1f,size.x/720f);
            var content=shopScroll.content;
            content.localScale=new Vector3(scale,scale,1);
            // Preserve the authored visible content height; hidden bundle sections consume no space.
            coinOffers.localScale=Vector3.one;
            shopScroll.StopMovement();
            shopScroll.verticalNormalizedPosition=1f;
        }
    }
}
