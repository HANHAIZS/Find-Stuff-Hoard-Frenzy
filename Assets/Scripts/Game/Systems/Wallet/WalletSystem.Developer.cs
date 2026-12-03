#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClutterHunt
{
    public sealed partial class WalletSystem
    {
        private bool DeveloperInputBlocked=>menu.DeveloperPanelOpen.Value||menu.DeveloperBusy.Value;
        internal bool DeveloperCoins()
        {
            if(model.Coins.Value>int.MaxValue-1000)return false;
            model.Coins.Value+=1000;pending=true;Persist();return !pending;
        }
        internal bool DeveloperEnergy()
        {
            pending|=RecoverAt(clock.UtcNow.UtcDateTime.Ticks);
            if(model.Energy.Value>=MaxEnergy){Persist();return false;}
            var next=model.Energy.Value+1;if(next==MaxEnergy)model.NextEnergyAtTicks=0;
            model.Energy.Value=next;pending=true;Persist();return !pending;
        }
        internal void DeveloperReload()
        {
            var data=model.Repository.Load();model.PurchaseTransactions.Clear();model.PurchaseTransactions.AddRange(data.purchaseTransactions??new string[0]);model.NextEnergyAtTicks=data.nextEnergyAtTicks;
            model.Coins.Value=data.coins;model.Energy.Value=data.energy;model.SaveNotice.Value=model.Repository.Error;
            pending=model.Repository.NeedsRepair;
        }
    }
}
#endif
