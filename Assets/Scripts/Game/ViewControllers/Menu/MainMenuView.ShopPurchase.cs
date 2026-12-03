using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private string shopPurchasePopupResource=ShopPurchasePopupView.ResourceKey;
        private ShopPurchasePopupView shopPurchasePopup;
        private bool disposingShopPurchase;
        private void ShowShopPurchasePopup()
        {
            if(purchaseModel==null||string.IsNullOrEmpty(purchaseModel.Failure.Value))return;
            if(disposingShopPurchase||model.Selected.Value!=MenuTab.Shop||model.Loading.Value||model.SettingsOpen.Value||model.ShopPurchaseOpen.Value||model.EnergyShortageOpen.Value)return;
            try
            {
                if(shopPurchasePopup==null)
                {
                    if(popupHost==null)throw new InvalidOperationException("Shop purchase popup host is missing.");
                    var prefab=Resources.Load<GameObject>(shopPurchasePopupResource);
                    if(prefab==null||prefab.GetComponent<ShopPurchasePopupView>()==null)
                        throw new InvalidOperationException("Shop purchase resource is unavailable: "+shopPurchasePopupResource);
                    var instance=Instantiate(prefab,popupHost,false);
                    try
                    {
                        var view=instance.GetComponent<ShopPurchasePopupView>();view.Initialize(OnShopPurchaseClosed);
                        popupRouter.Register(view);shopPurchasePopup=view;
                    }
                    catch{Destroy(instance);throw;}
                }
                if(!popupRouter.Show(ShopPurchasePopupView.Id,UiPopupOpenMode.Replace))throw new InvalidOperationException("Shop purchase popup could not open.");
                this.SendCommand(new SetShopPurchaseOpenCommand(true));
                if(!model.ShopPurchaseOpen.Value)shopPurchasePopup.Close();
                else shopScroll.StopMovement();
            }
            catch(Exception error)
            {
                if(shopPurchasePopup!=null){popupRouter.Unregister(shopPurchasePopup);Destroy(shopPurchasePopup.gameObject);shopPurchasePopup=null;}
                // This attempt owns no modal gate until a view has opened successfully.
                Debug.LogWarning(error.Message,this);ShowNotice("Unable to open purchase message. Please try again.");
            }
        }
        private void OnShopPurchaseClosed(ShopPurchasePopupView popup)
        {
            if(disposingShopPurchase)return;
            popupRouter.NotifyClosed(popup);this.SendCommand(new DismissShopPurchaseFailureCommand());this.SendCommand(new SetShopPurchaseOpenCommand(false));
        }
        private void DisposeShopPurchase()
        {
            disposingShopPurchase=true;
            if(shopPurchasePopup!=null){popupRouter.Unregister(shopPurchasePopup);shopPurchasePopup.Close();Destroy(shopPurchasePopup.gameObject);shopPurchasePopup=null;}
            if(model!=null&&model.ShopPurchaseOpen.Value)this.SendCommand(new SetShopPurchaseOpenCommand(false));
        }
    }
}
