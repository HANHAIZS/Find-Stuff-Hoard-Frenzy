using System;
using GameFoundation.Core;
using QFramework;
namespace ClutterHunt
{
    public sealed partial class WalletSystem : AbstractSystem
    {
        public const int MaxEnergy=5;
        public const int CoinAddition=1600;
        public const int EnergyRefillCost=900;
        private const long Interval=TimeSpan.TicksPerMinute*15;
        private WalletModel model;
        private MenuModel menu;
        private IFoundationClock clock;
        private bool pending, buyingEnergy;
        protected override void OnInit()
        {
            model=this.GetModel<WalletModel>();menu=this.GetModel<MenuModel>();
            clock=this.GetUtility<IFoundationClock>();pending=model.Repository.NeedsRepair;Refresh();
        }
        public int SecondsUntilRecovery
        {
            get
            {
                if(model.Energy.Value>=MaxEnergy)return 0;
                if(model.NextEnergyAtTicks==0)return (int)(Interval/TimeSpan.TicksPerSecond);
                var remaining=model.NextEnergyAtTicks-clock.UtcNow.UtcDateTime.Ticks;
                return (int)Math.Max(0,Math.Min(Interval/TimeSpan.TicksPerSecond,
                    Math.Ceiling((double)remaining/TimeSpan.TicksPerSecond)));
            }
        }
        internal void Add(WalletCurrency currency)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DeveloperInputBlocked)return;
#endif
            if(menu.Loading.Value||menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value)return;
            var now=clock.UtcNow.UtcDateTime.Ticks;
            pending|=RecoverAt(now);
            if(currency==WalletCurrency.Coins&&model.Coins.Value<=int.MaxValue-CoinAddition)
            {
                model.Coins.Value+=CoinAddition;pending=true;
            }
            else if(currency==WalletCurrency.Energy&&model.Energy.Value<MaxEnergy)
            {
                model.Energy.Value++;pending=true;
                if(model.Energy.Value==MaxEnergy)model.NextEnergyAtTicks=0;
            }
            Persist();
        }
        internal bool TrySpendEnergy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DeveloperInputBlocked)return false;
#endif
            if(menu.Loading.Value||menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value)return false;
            var now=clock.UtcNow.UtcDateTime.Ticks;
            pending|=RecoverAt(now);
            if(model.Energy.Value==0){Persist();return false;}
            model.Energy.Value--;
            if(model.NextEnergyAtTicks==0)model.NextEnergyAtTicks=now+Interval;
            pending=true;Persist();return true;
        }
        internal void RefundEnergy()
        {
            pending|=RecoverAt(clock.UtcNow.UtcDateTime.Ticks);
            if(model.Energy.Value<MaxEnergy)model.Energy.Value++;
            if(model.Energy.Value==MaxEnergy)model.NextEnergyAtTicks=0;
            pending=true;Persist();
        }
        internal bool TrySpendCoins(int amount)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DeveloperInputBlocked)return false;
#endif
            if (amount <= 0 || menu.Loading.Value || menu.SettingsOpen.Value || menu.ShopPurchaseOpen.Value ||
                menu.LevelQuitOpen.Value || menu.EnergyShortageOpen.Value || model.Coins.Value < amount) return false;
            model.Coins.Value -= amount;
            pending = true;
            Persist();
            return true;
        }

        internal bool BuyEnergy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(DeveloperInputBlocked)return false;
#endif
            if (buyingEnergy || !menu.EnergyShortageOpen.Value || menu.Loading.Value || menu.SettingsOpen.Value ||
                menu.ShopPurchaseOpen.Value || menu.LevelQuitOpen.Value) return false;
            buyingEnergy=true;
            try
            {
                pending |= RecoverAt(clock.UtcNow.UtcDateTime.Ticks);
                if (model.Energy.Value >= MaxEnergy || model.Coins.Value < EnergyRefillCost)
                { Persist();return false; }
                model.NextEnergyAtTicks=0;
                model.Coins.Value-=EnergyRefillCost;
                model.Energy.Value=MaxEnergy;
                pending=true;menu.Notice.Value=null;Persist();return true;
            }
            finally { buyingEnergy=false; }
        }

        internal void Refresh()
        {
            if(RecoverAt(clock.UtcNow.UtcDateTime.Ticks)){pending=true;Persist();}
        }
        private bool RecoverAt(long now)
        {
            if(model.Energy.Value>=MaxEnergy)
            {
                if(model.NextEnergyAtTicks==0)return false;
                model.NextEnergyAtTicks=0;return true;
            }
            var next=model.NextEnergyAtTicks;
            if(next==0||next>now+Interval)
            {
                model.NextEnergyAtTicks=now+Interval;return true;
            }
            if(now<next)return false;
            var gained=(int)Math.Min(MaxEnergy-model.Energy.Value,1+(now-next)/Interval);
            var recoveredEnergy=model.Energy.Value+gained;
            // Publish a consistent deadline before energy observers render the recovered balance.
            model.NextEnergyAtTicks=recoveredEnergy==MaxEnergy?0:next+gained*Interval;
            model.Energy.Value=recoveredEnergy;
            return true;
        }
        internal void Persist()
        {
            if(!pending)return;
            pending=!model.Repository.Save(new WalletSaveData{
                coins=model.Coins.Value,energy=model.Energy.Value,nextEnergyAtTicks=model.NextEnergyAtTicks,purchaseTransactions=model.PurchaseTransactions.ToArray()});
            model.SaveNotice.Value=model.Repository.Error;
        }
    }
}
