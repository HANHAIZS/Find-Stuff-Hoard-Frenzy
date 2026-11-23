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
        protected override void OnInit() { }
    }
}
