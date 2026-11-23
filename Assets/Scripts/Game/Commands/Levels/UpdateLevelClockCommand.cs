using QFramework;
namespace ClutterHunt
{
    // Scene-owned reusable commands cache their dependency after the first execution.
    public sealed class UpdateLevelClockCommand : AbstractCommand
    {
        private readonly bool active;
        private LevelSystem cachedLevel;
        public UpdateLevelClockCommand(bool active) { this.active = active; }
        protected override void OnExecute()
        {
            var level = cachedLevel ?? (cachedLevel = this.GetSystem<LevelSystem>());
            level.UpdateClock(active);
        }
    }
}
