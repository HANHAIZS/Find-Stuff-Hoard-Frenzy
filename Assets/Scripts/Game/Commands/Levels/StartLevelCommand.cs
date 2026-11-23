using QFramework;

namespace ClutterHunt
{
    public sealed class StartLevelCommand : AbstractCommand
    {
        private readonly LevelDefinition definition;
        private readonly int levelNumber;

        public StartLevelCommand(LevelDefinition definition, int levelNumber = 0)
        {
            this.definition = definition;
            this.levelNumber = levelNumber;
        }

        protected override void OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            level.Start(definition, levelNumber);
        }
    }
}
