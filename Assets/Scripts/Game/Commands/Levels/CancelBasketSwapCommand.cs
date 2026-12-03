using QFramework;
namespace ClutterHunt
{
    public sealed class CancelBasketSwapCommand : AbstractCommand
    {
        private readonly BasketSwapPlan plan;
        public CancelBasketSwapCommand(BasketSwapPlan plan) { this.plan = plan; }
        protected override void OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            level.CancelBasketSwap(plan);
        }
    }
}
