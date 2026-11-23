using QFramework;
namespace ClutterHunt
{
    public sealed class ClaimVictoryRewardCommand:AbstractCommand<VictoryReward>
    {
        protected override VictoryReward OnExecute()
        {
            var level=this.GetSystem<LevelSystem>();return level.ClaimVictoryReward();
        }
    }
}
