using QFramework;

namespace ClutterHunt
{
    public sealed class CancelMagnetCollectionCommand : AbstractCommand
    {
        private readonly MagnetCollectionPlan plan;

        public CancelMagnetCollectionCommand(MagnetCollectionPlan plan)
        {
            this.plan = plan;
        }

        protected override void OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            level.CancelMagnetCollection(plan);
        }
    }
}
