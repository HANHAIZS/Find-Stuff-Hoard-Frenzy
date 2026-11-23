using QFramework;
namespace ClutterHunt
{
    public sealed class SelectMenuTabCommand : AbstractCommand
    {
        private readonly MenuTab tab;
        public SelectMenuTabCommand(MenuTab tab) { this.tab = tab; }
        protected override void OnExecute()
        {
            var model = this.GetModel<MenuModel>();
            if (!model.Loading.Value && !model.SettingsOpen.Value && !model.ShopPurchaseOpen.Value && !model.LevelQuitOpen.Value && !model.EnergyShortageOpen.Value && tab >= MenuTab.Shop && tab <= MenuTab.Levels)
                model.Selected.Value = tab;
        }
    }
}
