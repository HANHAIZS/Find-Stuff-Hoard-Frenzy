using QFramework;
namespace ClutterHunt
{
    public sealed class SetShopPurchaseOpenCommand : AbstractCommand
    {
        private readonly bool open;
        public SetShopPurchaseOpenCommand(bool open){this.open=open;}
        protected override void OnExecute()
        {
            var menu=this.GetModel<MenuModel>();
            if(!open||(!menu.Loading.Value&&!menu.SettingsOpen.Value&&!menu.LevelQuitOpen.Value&&!menu.EnergyShortageOpen.Value&&menu.Selected.Value==MenuTab.Shop))
                menu.ShopPurchaseOpen.Value=open;
        }
    }
}
