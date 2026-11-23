using QFramework;

namespace ClutterHunt
{
    public sealed class UnlockLevelStorageCommand : AbstractCommand<bool>
    {
        private readonly int? stashSlot;

        public UnlockLevelStorageCommand(int? stashSlot = null)
        {
            this.stashSlot = stashSlot;
        }

        protected override bool OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.UnlockStorage(stashSlot);
        }
    }
}
