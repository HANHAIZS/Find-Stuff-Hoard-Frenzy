namespace ClutterHunt
{
    /// <summary>Round-local reservation of two distinct order identities and their progress.</summary>
    public sealed class BasketSwapPlan
    {
        public int Slot { get; }
        public LevelOrder Previous { get; }
        public LevelOrder Replacement { get; }
        public int PreviousCollected { get; }
        public int ReplacementCollected { get; }
        internal LevelDefinition Definition { get; }
        internal int PendingIndex { get; }
        internal int PreviousIndex { get; }
        internal int ReplacementIndex { get; }
        internal int PreviousCategory { get; }
        internal int ReplacementCategory { get; }
        internal int PreviousTarget { get; }
        internal int ReplacementTarget { get; }

        internal BasketSwapPlan(LevelModel model, int slot, int pendingIndex)
        {
            Definition = model.Definition;
            Slot = slot;
            PendingIndex = pendingIndex;
            PreviousIndex = model.OrderIndexAt(slot);
            ReplacementIndex = model.PendingOrders[pendingIndex];
            Previous = Definition.orders[PreviousIndex];
            Replacement = Definition.orders[ReplacementIndex];
            PreviousCollected = model.CollectedAt(slot);
            ReplacementCollected = model.ProgressForOrder(ReplacementIndex);
            PreviousCategory = Previous.category;
            ReplacementCategory = Replacement.category;
            PreviousTarget = Previous.target;
            ReplacementTarget = Replacement.target;
        }
    }
}
