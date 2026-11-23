using QFramework;
namespace ClutterHunt
{
    public enum MenuTab { Shop, Rank, Home, Team, Levels }
    public sealed class MenuModel : AbstractModel
    {
        public readonly BindableProperty<MenuTab> Selected = new BindableProperty<MenuTab>(MenuTab.Home);
        public readonly BindableProperty<bool> Loading = new BindableProperty<bool>(false);
        public readonly BindableProperty<string> Notice = new BindableProperty<string>(null);
        public readonly BindableProperty<bool> ShopPurchaseOpen = new BindableProperty<bool>(false);
        public readonly BindableProperty<bool> SettingsOpen = new BindableProperty<bool>(false);
        public readonly BindableProperty<bool> LevelQuitOpen = new BindableProperty<bool>(false);
        public readonly BindableProperty<bool> EnergyShortageOpen = new BindableProperty<bool>(false);
        public readonly BindableProperty<bool> TransitionVisible = new BindableProperty<bool>(false);
        public readonly BindableProperty<float> LoadingProgress = new BindableProperty<float>(0f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal int DeveloperClosedFrame=-1;
        public bool DeveloperKeyboardBlocked=>DeveloperPanelOpen.Value||DeveloperBusy.Value||DeveloperClosedFrame==UnityEngine.Time.frameCount;
        public readonly BindableProperty<bool> DeveloperPanelOpen=new BindableProperty<bool>(false);
        public readonly BindableProperty<bool> DeveloperBusy=new BindableProperty<bool>(false);
        public readonly BindableProperty<bool> DeveloperResetConfirmation=new BindableProperty<bool>(false);
        public readonly BindableProperty<string> DeveloperMessage=new BindableProperty<string>(null);
#endif
        protected override void OnInit() { }
    }
}
