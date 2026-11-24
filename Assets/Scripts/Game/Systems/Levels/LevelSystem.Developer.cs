#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        internal bool DeveloperComplete()
        {
            if(model.CurrentLevel<1||levelNumber!=model.CurrentLevel||model.Definition==null||model.Status==LevelStatus.Won)return false;
            UpdateClock(false);model.DeveloperFinishBoard();CheckVictory(true);return model.Status==LevelStatus.Won;
        }
    }
}
#endif
