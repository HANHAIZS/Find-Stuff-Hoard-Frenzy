using QFramework;
namespace ClutterHunt
{
    public sealed class BeginLevelTimeFreezeCommand : AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.BeginTimeFreeze();
        }
    }
}
