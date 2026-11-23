using QFramework;
namespace ClutterHunt
{
    public sealed class StartGameCommand : AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var navigation=this.GetSystem<MenuNavigationSystem>();
            return navigation.StartGame();
        }
    }
}
