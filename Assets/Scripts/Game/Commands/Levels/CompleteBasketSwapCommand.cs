using QFramework;
namespace ClutterHunt
{
    public sealed class CompleteBasketSwapCommand : AbstractCommand<bool>
    {
        private readonly BasketSwapPlan plan;
        public CompleteBasketSwapCommand(BasketSwapPlan plan) { this.plan = plan; }
        protected override bool OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.CompleteBasketSwap(plan);
        }
    }
}
