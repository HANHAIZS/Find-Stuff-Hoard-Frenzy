using QFramework;
namespace ClutterHunt
{
    public sealed class OpenGameSceneCommand : AbstractCommand<bool>
    {
        private readonly int level;
        private readonly MenuTab menuTab;
        // Zero returns to the menu; negative opens the current progression level.
        public OpenGameSceneCommand(int level = -1, MenuTab menuTab = MenuTab.Home) { this.level = level; this.menuTab = menuTab; }
        protected override bool OnExecute()
        {
            var navigation = this.GetSystem<MenuNavigationSystem>();
            return navigation.Open(level, menuTab);
        }
    }
    public sealed class PersistProgressCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            var progress = this.GetSystem<ProgressSystem>();
            progress.Persist();
        }
    }
}
