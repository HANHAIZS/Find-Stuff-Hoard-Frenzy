using System.Collections.Generic;

namespace ClutterHunt
{
    /// <summary>A reservation of real item instances; gameplay changes only on completion.</summary>
    public sealed class MagnetCollectionPlan
    {
        public int Slot { get; }
        public LevelOrder Order { get; }
        public int InitialCollected { get; }
        public IReadOnlyList<int> Items { get; }
        public IReadOnlyList<bool> FromStash { get; }
        internal LevelDefinition Definition { get; }
        internal int Category { get; }
        internal int Target { get; }

        internal MagnetCollectionPlan(LevelDefinition definition, int slot, LevelOrder order,
            int initialCollected, List<int> items, List<bool> fromStash)
        {
            Definition = definition;
            Slot = slot;
            Order = order;
            Category = order.category;
            Target = order.target;
            InitialCollected = initialCollected;
            Items = System.Array.AsReadOnly(items.ToArray());
            FromStash = System.Array.AsReadOnly(fromStash.ToArray());
        }
    }
}
