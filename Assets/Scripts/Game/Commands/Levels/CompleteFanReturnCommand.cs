using QFramework;
namespace ClutterHunt
{
    public sealed class CompleteFanReturnCommand : AbstractCommand<bool>
    {
        private readonly FanReturnPlan plan;
        public CompleteFanReturnCommand(FanReturnPlan plan) { this.plan = plan; }
        protected override bool OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.CompleteFanReturn(plan);
        }
    }
}
