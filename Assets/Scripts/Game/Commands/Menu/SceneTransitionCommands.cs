using QFramework;
namespace ClutterHunt
{
    public sealed class AdvanceSceneTransitionCommand : AbstractCommand
    {
        private readonly float deltaTime;
        private readonly bool foreground;
        public AdvanceSceneTransitionCommand(float deltaTime,bool foreground=true){this.deltaTime=deltaTime;this.foreground=foreground;}
        protected override void OnExecute()
        {
            var navigation=this.GetSystem<MenuNavigationSystem>();navigation.AdvanceTransition(deltaTime,foreground);
        }
    }
    public sealed class ReleaseSceneTransitionCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            var navigation=this.GetSystem<MenuNavigationSystem>();navigation.ReleaseTransition();
        }
    }
}
