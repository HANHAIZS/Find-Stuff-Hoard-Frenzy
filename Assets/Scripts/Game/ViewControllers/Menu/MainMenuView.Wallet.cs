using System.Globalization;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private Text coinsLabel;
        [SerializeField] private Text energyLabel;
        [SerializeField] private Text energyCountLabel;
        [SerializeField] private Button addCoinsButton;
        [SerializeField] private Button addEnergyButton;
        private WalletModel wallet;
        private WalletSystem walletSystem;
        private float nextWalletRefresh;
        private void BindWallet()
        {
            wallet=this.GetModel<WalletModel>();
            walletSystem=this.GetSystem<WalletSystem>();
            addCoinsButton.onClick.AddListener(()=>
            {
                if(!isActiveAndEnabled||!pageInput.interactable||!addCoinsButton.gameObject.activeInHierarchy)return;
                this.SendCommand(new SelectMenuTabCommand(MenuTab.Shop));
            });
            addEnergyButton.onClick.AddListener(()=>
            {
                if(!isActiveAndEnabled||!pageInput.interactable||!addEnergyButton.gameObject.activeInHierarchy)return;
                ShowMoreLives();
            });
            subscriptions.Add(wallet.Coins.Register(RenderCoins));
            subscriptions.Add(wallet.Energy.Register(RenderEnergy));
            subscriptions.Add(wallet.SaveNotice.Register(ShowNotice));
            RenderCoins(wallet.Coins.Value);RenderEnergy(wallet.Energy.Value);
            this.SendCommand(new RefreshWalletCommand());
            RenderRecoveryCountdown();
            this.SendCommand(new PersistWalletCommand());
            ShowNotice(wallet.SaveNotice.Value);
            nextWalletRefresh=Time.unscaledTime+1f;
        }
        private void RenderWalletVisibility()
        {
            walletCoins.gameObject.SetActive(selected==(int)MenuTab.Home||selected==(int)MenuTab.Shop);
            walletEnergy.gameObject.SetActive(selected==(int)MenuTab.Home);
        }
        private void RenderCoins(int value)=>coinsLabel.text=value.ToString(CultureInfo.InvariantCulture);
        private void RenderEnergy(int value)
        {
            energyCountLabel.text=value.ToString(CultureInfo.InvariantCulture);
            addEnergyButton.gameObject.SetActive(value<WalletSystem.MaxEnergy);
            RenderRecoveryCountdown();
        }
        private void RenderRecoveryCountdown()
        {
            if(wallet.Energy.Value>=WalletSystem.MaxEnergy){energyLabel.text="FULL";return;}
            var seconds=walletSystem.SecondsUntilRecovery;
            energyLabel.text=(seconds/60).ToString("00",CultureInfo.InvariantCulture)+":"+
                (seconds%60).ToString("00",CultureInfo.InvariantCulture);
        }
        private void TickWallet()
        {
            if(Time.unscaledTime<nextWalletRefresh)return;
            nextWalletRefresh=Time.unscaledTime+1f;
            this.SendCommand(new RefreshWalletCommand());
            RenderRecoveryCountdown();
        }
    }
}
