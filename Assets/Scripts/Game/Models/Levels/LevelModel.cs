using System.Collections.Generic;
using QFramework;

namespace ClutterHunt
{
    public enum LevelStatus { Playing, Won, Failed }
    public enum PickupStatus { Ignored, Covered, Order, Stash }

    public readonly struct Pickup
    {
        public readonly PickupStatus Status;
        public readonly int Item;
        public readonly int Destination;
        public readonly LevelOrder Order;

        public Pickup(PickupStatus status, int item = -1, int destination = -1, LevelOrder order = null)
        {
            Status = status;
            Item = item;
            Destination = destination;
            Order = order;
        }
    }

    public sealed partial class LevelModel : AbstractModel
    {
        public const int InitialTimeLimitSeconds = 900;
        public const int OpenOrders = 2;
        public const int StashCapacity = 5;
        public const int MaxOpenOrders = OpenOrders + 1;
        public const int MaxStashCapacity = StashCapacity + 2;

        private readonly List<int> stash = new List<int>(MaxStashCapacity);
        private readonly List<int> openStashSlots = new List<int>(MaxStashCapacity);
        private readonly int[] orderIndices = new int[MaxOpenOrders];
        private readonly List<int> pendingOrders = new List<int>();
        private int[] orderProgress;
        private bool[] remaining;

        public LevelDefinition Definition { get; private set; }
        public int CurrentLevel { get; internal set; }
        public long ReadyGeneration { get; internal set; }
        public LevelStatus Status { get; internal set; }
        public int RemainingCount { get; private set; }
        public double ElapsedSeconds { get; internal set; }
        public double FreezeSecondsRemaining { get; internal set; }
        public bool MagnetActive { get; internal set; }
        public bool SwapActive { get; internal set; }
        public bool FanActive { get; internal set; }
        public double TimeLimitSeconds { get; internal set; }
        public double RemainingSeconds => System.Math.Max(0, TimeLimitSeconds-ElapsedSeconds);
        public bool TimeExpired { get; internal set; }
        public int VictoryStars { get; internal set; }
        public bool VictoryRewardClaimed { get; internal set; }
        public int OrderSlotCount { get; private set; }
        public int CurrentStashCapacity => openStashSlots.Count;
        internal IReadOnlyList<bool> RemainingItems => remaining;
        public IReadOnlyList<int> Stash => stash;
        internal List<int> MutableStash => stash;
        internal IReadOnlyList<int> PendingOrders => pendingOrders;
        internal int OrderIndexAt(int slot) => orderIndices[slot];
        internal int ProgressForOrder(int index) => orderProgress[index];

        public LevelOrder OrderAt(int slot) =>
            slot >= OrderSlotCount || orderIndices[slot] < 0 ? null : Definition.orders[orderIndices[slot]];
        public int CollectedAt(int slot) => orderIndices[slot] < 0 ? 0 : orderProgress[orderIndices[slot]];
        public bool HasItem(int index) => remaining[index];
        public bool IsStashSlotOpen(int slot) => openStashSlots.Contains(slot);
        public int StashSlotAt(int index) => openStashSlots[index];

        public int StashedItemAt(int slot)
        {
            var index = openStashSlots.IndexOf(slot);
            return index >= 0 && index < stash.Count ? stash[index] : -1;
        }

        protected override void OnInit() { }

        internal void Reset(LevelDefinition definition)
        {
            Definition = definition;
            Status = LevelStatus.Playing;
            ElapsedSeconds = 0;
            FreezeSecondsRemaining = 0;
            MagnetActive = false;
            SwapActive = false;
            FanActive = false;
            TimeLimitSeconds = definition.timeLimitSeconds > 0 ? definition.timeLimitSeconds : InitialTimeLimitSeconds;
            TimeExpired = false;
            VictoryStars = 0;
            VictoryRewardClaimed=false;
            RemainingCount = definition.placements.Length;
            remaining = new bool[RemainingCount];
            for (var i = 0; i < remaining.Length; i++)
                remaining[i] = true;
            stash.Clear();
            openStashSlots.Clear();
            for (var slot = 0; slot < StashCapacity; slot++)
                openStashSlots.Add(slot);
            pendingOrders.Clear();
            orderProgress = new int[definition.orders.Length];
            for (var i = 0; i < definition.orders.Length; i++) pendingOrders.Add(i);
            for (var i = 0; i < orderIndices.Length; i++) orderIndices[i] = -1;
            OrderSlotCount = OpenOrders;
            for (var slot = 0; slot < OrderSlotCount; slot++)
                Advance(slot);
        }

        internal bool OpenExtraOrderBox()
        {
            if (OrderSlotCount == MaxOpenOrders)
                return false;

            Advance(OrderSlotCount);
            OrderSlotCount++;
            return true;
        }

        internal bool OpenExtraStashSlot(int slot)
        {
            if (slot < StashCapacity || slot >= MaxStashCapacity || IsStashSlotOpen(slot))
                return false;

            // Preserve where existing items sit when an earlier numbered slot opens later.
            openStashSlots.Add(slot);
            return true;
        }

        internal void Advance(int slot)
        {
            orderIndices[slot] = pendingOrders.Count > 0 ? pendingOrders[0] : -1;
            if (pendingOrders.Count > 0) pendingOrders.RemoveAt(0);
        }

        internal void RemoveItem(int index)
        {
            remaining[index] = false;
            RemainingCount--;
        }

        internal void RestoreItem(int index)
        {
            if (remaining[index]) return;
            remaining[index] = true;
            RemainingCount++;
        }

        internal void AddToOrder(int slot) => orderProgress[orderIndices[slot]]++;

        internal void SwapPendingOrder(int slot, int pendingIndex)
        {
            var previous = orderIndices[slot];
            orderIndices[slot] = pendingOrders[pendingIndex];
            pendingOrders[pendingIndex] = previous;
        }
    }
}
