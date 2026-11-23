using QFramework;
namespace ClutterHunt
{
    public sealed class GameplayReadyCommand:AbstractCommand
    {
        private readonly long generation;
        public GameplayReadyCommand(long generation){this.generation=generation;}
        protected override void OnExecute(){var navigation=this.GetSystem<MenuNavigationSystem>();navigation.ReportReady(generation);}
    }
    public sealed class GameplayFailedCommand:AbstractCommand
    {
        private readonly long generation;
        public GameplayFailedCommand(long generation){this.generation=generation;}
        protected override void OnExecute(){var navigation=this.GetSystem<MenuNavigationSystem>();navigation.ReportFailure(generation);}
    }
    public sealed class ReleaseGameplayViewCommand:AbstractCommand
    {
        private readonly long generation;
        public ReleaseGameplayViewCommand(long generation){this.generation=generation;}
        protected override void OnExecute(){var navigation=this.GetSystem<MenuNavigationSystem>();navigation.ReleaseView(generation);}
    }
    public sealed class InvalidGameplayContextCommand:AbstractCommand
    {
        protected override void OnExecute(){var navigation=this.GetSystem<MenuNavigationSystem>();navigation.InvalidGameplayContext();}
    }
#if UNITY_EDITOR
    public sealed class PreviewGameplayCommand:AbstractCommand<bool>
    {
        private readonly int level;
        public PreviewGameplayCommand(int level){this.level=level;}
        protected override bool OnExecute(){var navigation=this.GetSystem<MenuNavigationSystem>();return navigation.Preview(level);}
    }
#endif
}
