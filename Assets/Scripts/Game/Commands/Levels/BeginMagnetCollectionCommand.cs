using QFramework;

namespace ClutterHunt
{
    public sealed class BeginMagnetCollectionCommand : AbstractCommand<MagnetCollectionPlan>
    {

        protected override MagnetCollectionPlan OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.BeginMagnetCollection();
        }
    }
}
