using QFramework;
namespace ClutterHunt
{
    public sealed class SetEnergyShortageOpenCommand : AbstractCommand
    {
        private readonly bool open;
        public SetEnergyShortageOpenCommand(bool open) { this.open = open; }
        protected override void OnExecute()
        {
            var menu = this.GetModel<MenuModel>();
            var wallet = this.GetModel<WalletModel>();
            if (!open || (wallet.Energy.Value == 0 && !menu.Loading.Value && !menu.SettingsOpen.Value &&
                !menu.ShopPurchaseOpen.Value && !menu.LevelQuitOpen.Value))
                menu.EnergyShortageOpen.Value = open;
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
