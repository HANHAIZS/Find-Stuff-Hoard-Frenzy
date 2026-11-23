using QFramework;
namespace ClutterHunt
{
    public sealed class AdvanceSceneTransitionCommand : AbstractCommand
    {
        private readonly float deltaTime;
        public AdvanceSceneTransitionCommand(float deltaTime){this.deltaTime=deltaTime;}
        protected override void OnExecute()
        {
            var navigation=this.GetSystem<MenuNavigationSystem>();navigation.AdvanceTransition(deltaTime);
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
