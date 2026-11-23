namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        public const int VictoryCoinReward=30;
        private bool claimingVictoryReward;
        internal VictoryReward ClaimVictoryReward()
        {
            if(claimingVictoryReward||model.Definition==null||model.Status!=LevelStatus.Won||menu.Loading.Value||
                menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value)return new VictoryReward(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(menu.DeveloperPanelOpen.Value||menu.DeveloperBusy.Value)return new VictoryReward(false);
#endif
            if(model.VictoryRewardClaimed)return new VictoryReward(true);
            claimingVictoryReward=true;
            try
            {
                if(!wallet.TryGrantVictoryCoins(VictoryCoinReward,out var granted))return new VictoryReward(false);
                model.VictoryRewardClaimed=true;return new VictoryReward(true,granted);
            }
            finally{claimingVictoryReward=false;}
        }
    }
}
