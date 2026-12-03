using QFramework;
namespace ClutterHunt
{
    public sealed class CancelFanReturnCommand : AbstractCommand
    {
        private readonly FanReturnPlan plan;
        public CancelFanReturnCommand(FanReturnPlan plan) { this.plan = plan; }
        protected override void OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            level.CancelFanReturn(plan);
        }
    }
}
