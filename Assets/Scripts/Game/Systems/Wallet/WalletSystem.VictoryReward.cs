namespace ClutterHunt
{
    public sealed partial class WalletSystem
    {
        internal bool TryGrantVictoryCoins(int amount,out int granted)
        {
            granted=0;if(amount<=0||model.Coins.Value<0)return false;
            var delta=System.Math.Min(amount,int.MaxValue-model.Coins.Value);
            var total=model.Coins.Value+delta;
            if(!model.Repository.Save(new WalletSaveData{coins=total,energy=model.Energy.Value,nextEnergyAtTicks=model.NextEnergyAtTicks,purchaseTransactions=model.PurchaseTransactions.ToArray()}))
            {model.SaveNotice.Value=model.Repository.Error;return false;}
            pending=false;model.SaveNotice.Value=model.Repository.Error;model.Coins.Value=total;granted=delta;return true;
        }
    }
}
