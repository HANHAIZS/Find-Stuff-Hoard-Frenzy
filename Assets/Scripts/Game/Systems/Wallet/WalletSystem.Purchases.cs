using System;
using System.Linq;
namespace ClutterHunt
{
    public sealed partial class WalletSystem
    {
        internal bool CanStartStorePurchase(int amount)=>model.Repository.CanWrite&&amount>0&&model.Coins.Value>=0&&model.Coins.Value<=int.MaxValue-amount;
        internal bool TryGrantStoreCoins(string transaction,int amount)
        {
            if(string.IsNullOrWhiteSpace(transaction)||amount<=0)return false;
            if(model.PurchaseTransactions.Contains(transaction))return true;
            if(model.Coins.Value<0||model.Coins.Value>int.MaxValue-amount)return false;
            var data=new WalletSaveData{coins=model.Coins.Value+amount,energy=model.Energy.Value,nextEnergyAtTicks=model.NextEnergyAtTicks,
                purchaseTransactions=model.PurchaseTransactions.Concat(new[]{transaction}).ToArray()};
            if(!model.Repository.Save(data)){model.SaveNotice.Value=model.Repository.Error;return false;}
            model.PurchaseTransactions.Add(transaction);pending=false;model.SaveNotice.Value=null;model.Coins.Value=data.coins;return true;
        }
    }
}
