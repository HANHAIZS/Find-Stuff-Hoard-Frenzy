using QFramework;
namespace ClutterHunt
{
    public sealed class SetLevelQuitOpenCommand : AbstractCommand
    {
        private readonly bool open;
        public SetLevelQuitOpenCommand(bool open) { this.open = open; }
        protected override void OnExecute()
        {
            var menu = this.GetModel<MenuModel>();
            if (!open || (menu.SettingsOpen.Value && !menu.Loading.Value && !menu.ShopPurchaseOpen.Value && !menu.EnergyShortageOpen.Value))
                menu.LevelQuitOpen.Value = open;
        }
    }
    public sealed class ConfirmLevelQuitCommand : AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var navigation = this.GetSystem<MenuNavigationSystem>();
            return navigation.ConfirmLevelQuit();
        }
    }
}
