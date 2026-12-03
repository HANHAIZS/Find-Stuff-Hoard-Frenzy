using QFramework;
namespace ClutterHunt
{
    public sealed class BeginFanReturnCommand : AbstractCommand<FanReturnPlan>
    {
        protected override FanReturnPlan OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.BeginFanReturn();
        }
    }
}
