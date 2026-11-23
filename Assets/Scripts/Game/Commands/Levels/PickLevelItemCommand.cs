using QFramework;
using UnityEngine;

namespace ClutterHunt
{
    public sealed class PickLevelItemCommand : AbstractCommand<Pickup>
    {
        private readonly Vector2 position;

        public PickLevelItemCommand(Vector2 position)
        {
            this.position = position;
        }

        protected override Pickup OnExecute()
        {
            var level = this.GetSystem<LevelSystem>();
            return level.Pick(position);
        }
    }
}
