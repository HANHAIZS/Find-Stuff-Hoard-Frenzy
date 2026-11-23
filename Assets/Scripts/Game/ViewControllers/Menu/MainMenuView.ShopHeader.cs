using System;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private RectTransform shopAwning;
        [SerializeField] private CanvasGroup shopHeading;
        [SerializeField] private RectTransform walletCoins;
        [SerializeField] private RectTransform walletEnergy;
        private RectTransform walletHud;
        private Vector2 coinsAuthoredPosition;
        private Vector2 energyAuthoredPosition;
        private float shopAwningHeight;
        private float shopWalletBlend;
        private float shopWalletVelocity;
        private bool shopWalletAnimating;
        private void BindShopHeader()
        {
            if(shopAwning==null||shopHeading==null||walletCoins==null||walletEnergy==null)
                throw new InvalidOperationException("Shop header and wallet bindings are incomplete.");
            walletHud=(RectTransform)walletCoins.parent;
            coinsAuthoredPosition=walletCoins.anchoredPosition;
            energyAuthoredPosition=walletEnergy.anchoredPosition;
            shopAwningHeight=shopAwning.sizeDelta.y;
            shopWalletBlend=model.Selected.Value==MenuTab.Shop?1f:0f;
            ApplyShopWalletLayout();
        }
        private void RetargetShopHeader()
        {
            shopAwning.gameObject.SetActive(selected==(int)MenuTab.Shop);
            shopWalletAnimating=true;
        }
        private void TickShopHeader(float deltaTime)
        {
            if(!shopWalletAnimating||deltaTime<=0)return;
            var target=selected==(int)MenuTab.Shop?1f:0f;
            shopWalletBlend=Mathf.SmoothDamp(shopWalletBlend,target,ref shopWalletVelocity,.06f,Mathf.Infinity,deltaTime);
            if(Mathf.Abs(shopWalletBlend-target)<.0001f)
            {
                shopWalletBlend=target;shopWalletVelocity=0;shopWalletAnimating=false;
            }
            ApplyShopWalletLayout();
        }
        private void ApplyShopWalletLayout()
        {
            // Keep authored HOME endpoints; only the SHOP destination responds to safe width.
            var side=Mathf.Max(118f,safeArea.rect.width*.5f-118f);
            var center=walletHud.anchoredPosition.x;
            var coinsTarget=new Vector2(-side-center,coinsAuthoredPosition.y);
            var energyTarget=new Vector2(side-center,energyAuthoredPosition.y);
            walletCoins.anchoredPosition=Vector2.Lerp(coinsAuthoredPosition,coinsTarget,shopWalletBlend);
            walletEnergy.anchoredPosition=Vector2.Lerp(energyAuthoredPosition,energyTarget,shopWalletBlend);
            // Reveal the centered heading only after the currency panels clear its rectangle.
            shopHeading.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1f,shopWalletBlend));
        }
        private void RefreshShopHeaderLayout(Vector2 viewport,Vector2 safeMax)
        {
            var topInset=Mathf.Max(0,viewport.y*(1-safeMax.y));
            shopAwning.sizeDelta=new Vector2(0,shopAwningHeight+topInset);
            ApplyShopWalletLayout();
        }
    }
}
