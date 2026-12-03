using QFramework;
namespace ClutterHunt
{
    public sealed class CancelLevelTimeFreezeCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            level.CancelTimeFreeze();
        }
    }
}
