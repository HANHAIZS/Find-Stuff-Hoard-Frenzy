using QFramework;
namespace ClutterHunt
{
    public sealed partial class UserSettingsSystem : AbstractSystem
    {
        private UserSettingsModel model;private MenuModel menu;private bool pending;
        protected override void OnInit()
        {
            model=this.GetModel<UserSettingsModel>();menu=this.GetModel<MenuModel>();pending=model.Repository.NeedsRepair;
        }
        internal void Toggle(UserSetting setting)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(menu.DeveloperPanelOpen.Value||menu.DeveloperBusy.Value)return;
#endif
            if(!menu.SettingsOpen.Value||menu.Loading.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value)return;
            switch(setting)
            {
                case UserSetting.Music:model.Music.Value=!model.Music.Value;break;
                case UserSetting.Sound:model.Sound.Value=!model.Sound.Value;break;
                case UserSetting.Haptics:model.Haptics.Value=!model.Haptics.Value;break;
                default:return;
            }
            pending=true;Persist();
        }
        internal void Persist()
        {
            if(!pending)return;
            pending=!model.Repository.Save(new UserSettingsData{music=model.Music.Value,sound=model.Sound.Value,haptics=model.Haptics.Value});
            model.SaveNotice.Value=model.Repository.Error;
        }
    }
}
