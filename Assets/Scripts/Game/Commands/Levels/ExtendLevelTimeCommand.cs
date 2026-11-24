using QFramework;
namespace ClutterHunt
{
    public sealed class ExtendLevelTimeCommand:AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var level=this.GetSystem<LevelSystem>();return level.ExtendTime();
        }
    }
}
