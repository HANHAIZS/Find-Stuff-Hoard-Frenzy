using System;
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
        private void BindShop()
        {
            if(coinOffers==null||coinOfferButtons==null||coinOfferButtons.Length!=6||shopScroll==null||starterBundleButton==null||smallBundleButton==null)
                throw new InvalidOperationException("Shop offer bindings are incomplete.");
            foreach(var button in coinOfferButtons)button.onClick.AddListener(ShowShopPurchasePopup);
            starterBundleButton.onClick.AddListener(ShowShopPurchasePopup);
            smallBundleButton.onClick.AddListener(ShowShopPurchasePopup);
            subscriptions.Add(model.ShopPurchaseOpen.Register(_=>ApplyMenuInput()));
            RefreshShopLayout();
        }
        private void RefreshShopLayout()
        {
            if(shopScroll==null||safeArea==null)return;
            var size=safeArea.rect.size;if(size==lastShopSize)return;lastShopSize=size;
            // Keep every offer legible: adapt to width and scroll vertically instead of shrinking the entire store.
            var scale=Mathf.Min(1f,size.x/720f);
            var content=shopScroll.content;
            content.localScale=new Vector3(scale,scale,1);
            // Preserve authored section height so Bundles and every coin offer remain scrollable.
            coinOffers.localScale=Vector3.one;
            shopScroll.StopMovement();
            shopScroll.verticalNormalizedPosition=1f;
        }
    }
}
