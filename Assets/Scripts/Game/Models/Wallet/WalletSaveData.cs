using System;
namespace ClutterHunt
{
    public enum WalletCurrency { Coins, Energy }
    [Serializable] public sealed class WalletSaveData
    {
        public string[] purchaseTransactions=new string[0];
        public int coins=1600;
        public int energy=5;
        public long nextEnergyAtTicks;
    }
}
