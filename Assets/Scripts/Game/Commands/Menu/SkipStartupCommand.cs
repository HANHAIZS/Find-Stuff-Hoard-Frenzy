using QFramework;
namespace ClutterHunt
{
    public sealed class SkipStartupCommand:AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var navigation=this.GetSystem<MenuNavigationSystem>();
            return navigation.SkipStartup();
        }
    }
}
