using QFramework;
namespace ClutterHunt
{
    public sealed class ToggleUserSettingCommand : AbstractCommand
    {
        private readonly UserSetting setting;
        public ToggleUserSettingCommand(UserSetting setting){this.setting=setting;}
        protected override void OnExecute(){var settings=this.GetSystem<UserSettingsSystem>();settings.Toggle(setting);}
    }
    public sealed class PersistSettingsCommand : AbstractCommand
    {
        protected override void OnExecute(){var settings=this.GetSystem<UserSettingsSystem>();settings.Persist();}
    }
    public sealed class SetSettingsOpenCommand : AbstractCommand
    {
        private readonly bool open;
        public SetSettingsOpenCommand(bool open){this.open=open;}
        protected override void OnExecute()
        {
            var menu=this.GetModel<MenuModel>();
            if(!open||(!menu.Loading.Value&&!menu.ShopPurchaseOpen.Value&&!menu.LevelQuitOpen.Value&&!menu.EnergyShortageOpen.Value))menu.SettingsOpen.Value=open;
        }
    }
}
