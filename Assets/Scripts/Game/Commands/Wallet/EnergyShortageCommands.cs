using QFramework;
namespace ClutterHunt
{
    public sealed class SetEnergyShortageOpenCommand : AbstractCommand
    {
        private readonly bool open, manual;
        public SetEnergyShortageOpenCommand(bool open) : this(open,false) {}
        public SetEnergyShortageOpenCommand(bool open,bool manual) { this.open = open;this.manual=manual; }
        protected override void OnExecute()
        {
            var menu = this.GetModel<MenuModel>();
            var wallet = this.GetModel<WalletModel>();
            if (!open || ((manual || wallet.Energy.Value == 0) && !menu.Loading.Value && !menu.SettingsOpen.Value &&
                !menu.ShopPurchaseOpen.Value && !menu.LevelQuitOpen.Value))
            {
                if(open)menu.Notice.Value=null;
                menu.EnergyShortageOpen.Value=open;
            }
        }
    }
    public sealed class BuyEnergyCommand : AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var wallet = this.GetSystem<WalletSystem>();
            return wallet.BuyEnergy();
        }
    }
}
