using QFramework;
namespace ClutterHunt
{
    public sealed class BeginBasketSwapCommand : AbstractCommand<BasketSwapPlan>
    {
        protected override BasketSwapPlan OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.BeginBasketSwap();
        }
    }
}
