using System.Collections.Generic;
namespace ClutterHunt
{
    /// <summary>Reserves the newest stash instances, including a valid empty activation.</summary>
    public sealed class FanReturnPlan
    {
        public IReadOnlyList<int> Items { get; }
        internal LevelDefinition Definition { get; }
        internal IReadOnlyList<int> StashSnapshot { get; }
        internal FanReturnPlan(LevelModel model)
        {
            Definition = model.Definition;
            StashSnapshot = System.Array.AsReadOnly(new List<int>(model.Stash).ToArray());
            var selected = new List<int>(3);
            for (var i = model.Stash.Count - 1; i >= 0 && selected.Count < 3; i--) selected.Add(model.Stash[i]);
            Items = System.Array.AsReadOnly(selected.ToArray());
        }
    }
}
