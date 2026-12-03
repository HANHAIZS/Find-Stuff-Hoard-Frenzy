using System.Collections.Generic;
using UnityEngine;

namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        private BasketSwapPlan pendingSwap;
        private bool swapClockRequestedActive;

        internal BasketSwapPlan BeginBasketSwap()
        {
            if (pendingSwap != null || model.SwapActive || model.MagnetActive || model.FanActive) return null;
            UpdateClock(clockRunning);
            if (!clockRunning || model.Definition == null || model.Status != LevelStatus.Playing) return null;
            var slots = new List<int>(model.OrderSlotCount);
            for (var slot = 0; slot < model.OrderSlotCount; slot++)
            {
                var order = model.OrderAt(slot);
                if (order == null || model.CollectedAt(slot) >= order.target) continue;
                for (var p = 0; p < model.PendingOrders.Count; p++)
                {
                    var index = model.PendingOrders[p];
                    var next = model.Definition.orders[index];
                    if (next.category == order.category || model.ProgressForOrder(index) >= next.target) continue;
                    slots.Add(slot);
                    break;
                }
            }
            if (slots.Count == 0) return null;
            var selected = slots[Random.Range(0, slots.Count)];
            var candidates = new List<int>();
            for (var p = 0; p < model.PendingOrders.Count; p++)
            {
                var index = model.PendingOrders[p];
                var next = model.Definition.orders[index];
                if (next.category != model.OrderAt(selected).category && model.ProgressForOrder(index) < next.target) candidates.Add(p);
            }
            pendingSwap = new BasketSwapPlan(model, selected, candidates[Random.Range(0, candidates.Count)]);
            model.SwapActive = true;
            swapClockRequestedActive = true;
            clockRunning = false;
            return pendingSwap;
        }

        internal bool CompleteBasketSwap(BasketSwapPlan plan)
        {
            if (plan == null || !ReferenceEquals(plan, pendingSwap) || !model.SwapActive || model.Status != LevelStatus.Playing ||
                !ReferenceEquals(plan.Definition, model.Definition) || plan.Slot < 0 || plan.Slot >= model.OrderSlotCount ||
                plan.PendingIndex < 0 || plan.PendingIndex >= model.PendingOrders.Count ||
                model.OrderIndexAt(plan.Slot) != plan.PreviousIndex || model.PendingOrders[plan.PendingIndex] != plan.ReplacementIndex ||
                !ReferenceEquals(model.OrderAt(plan.Slot), plan.Previous) ||
                !ReferenceEquals(model.Definition.orders[plan.ReplacementIndex], plan.Replacement) ||
                plan.Previous.category != plan.PreviousCategory || plan.Previous.target != plan.PreviousTarget ||
                plan.Replacement.category != plan.ReplacementCategory || plan.Replacement.target != plan.ReplacementTarget ||
                model.CollectedAt(plan.Slot) != plan.PreviousCollected || model.ProgressForOrder(plan.ReplacementIndex) != plan.ReplacementCollected)
                return false;
            model.SwapPendingOrder(plan.Slot, plan.PendingIndex);
            ReleaseBasketSwap();
            FillFromStash(plan.Slot);
            Refill(plan.Slot);
            CheckVictory();
            return true;
        }

        internal void CancelBasketSwap(BasketSwapPlan plan)
        {
            if (plan == null || !ReferenceEquals(plan, pendingSwap)) return;
            ReleaseBasketSwap();
        }

        private void ReleaseBasketSwap()
        {
            var resumeClock = swapClockRequestedActive;
            UpdateClock(false);
            pendingSwap = null;
            model.SwapActive = false;
            UpdateClock(resumeClock);
        }
    }
}
