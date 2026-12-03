using QFramework;

namespace ClutterHunt
{
    public sealed class CompleteMagnetCollectionCommand : AbstractCommand<bool>
    {
        private readonly MagnetCollectionPlan plan;

        public CompleteMagnetCollectionCommand(MagnetCollectionPlan plan)
        {
            this.plan = plan;
        }

        protected override bool OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.CompleteMagnetCollection(plan);
        }
    }
}
