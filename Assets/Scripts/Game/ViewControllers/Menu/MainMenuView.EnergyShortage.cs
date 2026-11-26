using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private string energyShortageResource = EnergyShortagePopupView.ResourceKey;
        private EnergyShortagePopupHost energyShortage;
        private void BindEnergyShortage()
        {
            energyShortage = new EnergyShortagePopupHost(this, model, wallet, popupRouter, ApplyMenuInput, ShowNotice,()=>this.SendCommand(new SelectMenuTabCommand(MenuTab.Shop)));
            subscriptions.Add(model.EnergyShortageOpen.Register(_ => ApplyMenuInput()));
        }
        private void ShowMoreLives()
        {
            if(!isActiveAndEnabled || model.Selected.Value!=MenuTab.Home)return;
            if(energyShortage.Show(popupHost,energyShortageResource,true))
            {noticeUntil=0;notice.transform.parent.gameObject.SetActive(false);}
        }
        private void TryEnterLevel(int level = -1)
        {
            if (!isActiveAndEnabled || model.Loading.Value || model.SettingsOpen.Value || model.ShopPurchaseOpen.Value ||
                model.LevelQuitOpen.Value || model.EnergyShortageOpen.Value) return;
            if (!this.SendCommand<bool>(new OpenGameSceneCommand(level)) && wallet.Energy.Value == 0)
            {
                if (energyShortage.Show(popupHost, energyShortageResource))
                {
                    noticeUntil = 0;notice.transform.parent.gameObject.SetActive(false);
                }
            }
        }
        private void OnDisable() { ResetNavigationBounce();energyShortage?.Close();settingsPopup?.Close();shopPurchasePopup?.Close();UiMotion.FinishClosures(transform); }
    }
}
