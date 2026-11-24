using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string energyShortageResource = EnergyShortagePopupView.ResourceKey;
        private EnergyShortagePopupHost energyShortage;
        private CanvasGroup resultInput;
        private void InitializeEnergyShortage()
        {
            energyShortage = new EnergyShortagePopupHost(this, navigation, this.GetModel<WalletModel>(),
                levelSettingsRouter, RefreshLevelInput, ShowNotice,()=>
                {if(!this.SendCommand<bool>(new OpenGameSceneCommand(0,MenuTab.Shop)))ShowNotice(navigation.Notice.Value);});
        }
        private void OpenEnergyShortage()
        {
            if (energyShortage == null || navigation.Loading.Value || navigation.EnergyShortageOpen.Value) return;
            if (energyShortage.Show(popups, energyShortageResource))
            {
                noticeUntil = 0;if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            }
        }
    }
}
