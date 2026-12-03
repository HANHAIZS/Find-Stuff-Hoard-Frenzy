using GameFoundation.Core;
using GameFoundation.Save;
using QFramework;
namespace ClutterHunt
{
    public sealed class WalletModel : AbstractModel
    {
        public readonly BindableProperty<int> Coins=new BindableProperty<int>(1600);
        public readonly BindableProperty<int> Energy=new BindableProperty<int>(5);
        public readonly BindableProperty<string> SaveNotice=new BindableProperty<string>(null);
        internal readonly System.Collections.Generic.List<string> PurchaseTransactions=new System.Collections.Generic.List<string>();
        internal long NextEnergyAtTicks { get; set; }
        internal WalletRepository Repository { get; private set; }
        protected override void OnInit()
        {
            var store=this.GetUtility<ISaveStore>();var serializer=this.GetUtility<ISaveSerializer>();
            var clock=this.GetUtility<IFoundationClock>();
            Repository=new WalletRepository(store,serializer,clock);
            var data=Repository.Load();Coins.Value=data.coins;Energy.Value=data.energy;
            PurchaseTransactions.AddRange(data.purchaseTransactions??new string[0]);
            NextEnergyAtTicks=data.nextEnergyAtTicks;SaveNotice.Value=Repository.Error;
        }
    }
}
