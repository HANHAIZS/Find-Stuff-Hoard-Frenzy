using QFramework;

namespace ClutterHunt
{
    public sealed class ReviveFromStorageFullCommand : AbstractCommand<bool>
    {
        protected override bool OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.ReviveFromStorageFull();
        }
    }
}
