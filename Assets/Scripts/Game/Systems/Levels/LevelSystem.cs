using QFramework;
using GameFoundation.Core;
using UnityEngine;

namespace ClutterHunt
{
    public sealed partial class LevelSystem : AbstractSystem
    {
        private LevelModel model;
        private BoardGeometry board;
        private ProgressSystem progress;
        private int levelNumber;
        private WalletSystem wallet;
        private bool reviving;
        private IFoundationClock clock;
        private MenuModel menu;
        private double clockCheckpoint;
        private bool clockRunning;
        public const int StorageFullReviveCost = 900;
        internal bool CanReviveFromStorageFull => !reviving && model.Definition != null &&
            model.Status == LevelStatus.Failed && !model.TimeExpired && model.Stash.Count == model.CurrentStashCapacity && model.Stash.Count >= 3;

        protected override void OnInit()
        {
            model = this.GetModel<LevelModel>();
            progress = this.GetSystem<ProgressSystem>();
            wallet = this.GetSystem<WalletSystem>();
            clock = this.GetUtility<IFoundationClock>();
            menu = this.GetModel<MenuModel>();
        }

        internal void Start(LevelDefinition definition, int levelNumber = 0)
        {
            if (model.Definition != definition)
                board = new BoardGeometry(definition);
            pendingMagnet = null;
            pendingSwap = null;
            pendingFan = null;
            this.levelNumber = levelNumber;
            model.Reset(definition);
            clockCheckpoint = clock.RealtimeSinceStartup;
            clockRunning = true;
            if (levelNumber >= 1 && levelNumber <= LevelCatalog.Count)
            {
                model.OpenExtraOrderBox();
                model.OpenExtraStashSlot(5);model.OpenExtraStashSlot(6);
            }
        }

        internal Pickup Pick(Vector2 position)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(menu.DeveloperPanelOpen.Value||menu.DeveloperBusy.Value)return new Pickup(PickupStatus.Ignored);
#endif
            if (model.MagnetActive || model.SwapActive || model.FanActive || board == null || model.Status != LevelStatus.Playing)
                return new Pickup(PickupStatus.Ignored);

            UpdateClock(clockRunning);
            if(model.Status!=LevelStatus.Playing)return new Pickup(PickupStatus.Ignored);
            var item = board.Hit(position, model.RemainingItems);
            if (item < 0)
                return new Pickup(PickupStatus.Ignored);
            if (board.IsCovered(item, model.RemainingItems))
                return new Pickup(PickupStatus.Covered, item);

            model.RemoveItem(item);
            for (var slot = 0; slot < model.OrderSlotCount; slot++)
            {
                var order = model.OrderAt(slot);
                if (order?.category != Category(item))
                    continue;

                model.AddToOrder(slot);
                Refill(slot);
                CheckVictory();
                return new Pickup(PickupStatus.Order, item, slot, order);
            }

            var stash = model.MutableStash;
            var destination = model.StashSlotAt(stash.Count);
            stash.Add(item);
            if (stash.Count == model.CurrentStashCapacity)
                model.Status = LevelStatus.Failed;
            return new Pickup(PickupStatus.Stash, item, destination);
        }

        internal bool ReviveFromStorageFull()
        {
            if (!CanReviveFromStorageFull) return false;
            // Coins publish synchronously; observers must not reenter another revival.
            reviving = true;
            try
            {
                if (!wallet.TrySpendCoins(StorageFullReviveCost)) return false;
                var stash = model.MutableStash;
                for (var i = 0; i < 3; i++) model.RestoreItem(stash[i]);
                stash.RemoveRange(0, 3);
                model.Status = LevelStatus.Playing;
                clockCheckpoint = clock.RealtimeSinceStartup;
                clockRunning = false; // Resume only when the failure popup has released its gate.
                return true;
            }
            finally { reviving = false; }
        }

        internal bool UnlockStorage(int? stashSlot)
        {
            UpdateClock(clockRunning);
            if (model.SwapActive || model.MagnetActive || model.FanActive || (levelNumber >= 1 && levelNumber <= LevelCatalog.Count)) return false;
            if (model.Definition?.tapToUnlockExtras != true || model.Status != LevelStatus.Playing)
                return false;

            if (stashSlot.HasValue)
                return model.OpenExtraStashSlot(stashSlot.Value);
            if (!model.OpenExtraOrderBox())
                return false;

            var slot = model.OrderSlotCount - 1;
            FillFromStash(slot);
            Refill(slot);
            CheckVictory();
            return true;
        }

        internal void UpdateClock(bool active)
        {
            if (model.MagnetActive) magnetClockRequestedActive = active;
            if (model.SwapActive) swapClockRequestedActive = active;
            if (model.FanActive) fanClockRequestedActive = active;
            var now = (double)clock.RealtimeSinceStartup;
            if (clockRunning && !model.MagnetActive && !model.SwapActive && !model.FanActive && model.Definition != null && model.Status == LevelStatus.Playing)
            {
                var delta = System.Math.Max(0, now - clockCheckpoint);
                var frozen = System.Math.Min(delta, model.FreezeSecondsRemaining);
                model.FreezeSecondsRemaining -= frozen;
                model.ElapsedSeconds=System.Math.Min(model.TimeLimitSeconds,model.ElapsedSeconds+delta-frozen);
                if(model.ElapsedSeconds>=model.TimeLimitSeconds)
                {model.TimeExpired=true;model.Status=LevelStatus.Failed;}
            }
            if (model.Status != LevelStatus.Playing) model.FreezeSecondsRemaining = 0;
            clockCheckpoint = now;
            clockRunning = active && !model.MagnetActive && !model.SwapActive && !model.FanActive && model.Definition != null && model.Status == LevelStatus.Playing &&
                !menu.SettingsOpen.Value && !menu.LevelQuitOpen.Value && !menu.EnergyShortageOpen.Value && !menu.Loading.Value
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                && !menu.DeveloperPanelOpen.Value && !menu.DeveloperBusy.Value
#endif
                ;
        }

        private void CheckVictory(bool developerOverride=false)
        {
            if (model.Status == LevelStatus.Won) return;
            for (var slot = 0; slot < model.OrderSlotCount; slot++)
                if (model.OrderAt(slot) != null)
                    return;

            // All callers snapshot the clock before committing board changes.
            // A second sample here could time out an already completed pickup.
            if(!developerOverride&&model.Status!=LevelStatus.Playing)return;
            model.TimeExpired=false;
            model.VictoryStars = model.ElapsedSeconds <= 300 ? 3 : model.ElapsedSeconds <= 900 ? 2 : 1;
            model.Status = LevelStatus.Won;
            model.FreezeSecondsRemaining = 0;
            clockRunning = false;
            wallet.RefundEnergy();
            progress.RecordVictory(levelNumber);
        }

        private void Refill(int slot)
        {
            while (model.OrderAt(slot) != null && model.CollectedAt(slot) == model.OrderAt(slot).target)
            {
                model.Advance(slot);
                FillFromStash(slot);
            }
        }

        private void FillFromStash(int slot)
        {
            var order = model.OrderAt(slot);
            if (order == null)
                return;

            var stash = model.MutableStash;
            for (var index = 0; index < stash.Count && model.CollectedAt(slot) < order.target;)
            {
                if (Category(stash[index]) != order.category)
                {
                    index++;
                    continue;
                }
                var item=stash[index];
                stash.RemoveAt(index);
                model.AddToOrder(slot);
                this.SendEvent(new StashToOrderEvent(item,slot,order,model.CollectedAt(slot)));
            }
        }

        private int Category(int item)
        {
            var definition = model.Definition;
            return definition.shapes[definition.placements[item].shape].category;
        }
    }
}
