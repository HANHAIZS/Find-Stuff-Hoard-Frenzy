using System.Collections.Generic;
using UnityEngine;

namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        private MagnetCollectionPlan pendingMagnet;
        private bool magnetClockRequestedActive;

        internal MagnetCollectionPlan BeginMagnetCollection()
        {
            if (pendingMagnet != null || model.MagnetActive || model.SwapActive || model.FanActive) return null;
            UpdateClock(clockRunning);
            if (!clockRunning || model.Definition == null || model.Status != LevelStatus.Playing) return null;

            // Sample uniformly by order slot, so identical categories are separate candidates.
            var candidates = new List<MagnetCollectionPlan>(model.OrderSlotCount);
            for (var slot = 0; slot < model.OrderSlotCount; slot++)
            {
                var order = model.OrderAt(slot);
                if (order == null) continue;
                var missing = order.target - model.CollectedAt(slot);
                if (missing <= 0) continue;
                var items = new List<int>(missing);
                var sources = new List<bool>(missing);
                var selected = new HashSet<int>();
                foreach (var item in model.Stash)
                {
                    if (items.Count == missing) break;
                    if (item < 0 || item >= model.Definition.placements.Length || model.HasItem(item) ||
                        Category(item) != order.category || !selected.Add(item)) continue;
                    items.Add(item);
                    sources.Add(true);
                }
                for (var item = 0; item < model.Definition.placements.Length && items.Count < missing; item++)
                {
                    if (!model.HasItem(item) || Category(item) != order.category || !selected.Add(item)) continue;
                    items.Add(item);
                    sources.Add(false);
                }
                if (items.Count == missing)
                    candidates.Add(new MagnetCollectionPlan(model.Definition, slot, order, model.CollectedAt(slot), items, sources));
            }
            if (candidates.Count == 0) return null;
            pendingMagnet = candidates[Random.Range(0, candidates.Count)];
            model.MagnetActive = true;
            magnetClockRequestedActive = true;
            // The checkpoint was sampled before reserving; the effect consumes no countdown or freeze hold.
            clockRunning = false;
            return pendingMagnet;
        }

        internal bool CompleteMagnetCollection(MagnetCollectionPlan plan)
        {
            if (plan == null || !ReferenceEquals(plan, pendingMagnet) || !model.MagnetActive ||
                model.Status != LevelStatus.Playing || !ReferenceEquals(plan.Definition, model.Definition) ||
                plan.Slot < 0 || plan.Slot >= model.OrderSlotCount || !ReferenceEquals(plan.Order, model.OrderAt(plan.Slot)) ||
                plan.Order.category != plan.Category || plan.Order.target != plan.Target ||
                model.CollectedAt(plan.Slot) != plan.InitialCollected ||
                plan.Target - plan.InitialCollected != plan.Items.Count || plan.Items.Count != plan.FromStash.Count)
                return false;

            // Validate the entire transaction before removing any item or granting any credit.
            var unique = new HashSet<int>();
            for (var i = 0; i < plan.Items.Count; i++)
            {
                var item = plan.Items[i];
                if (item < 0 || item >= model.Definition.placements.Length || !unique.Add(item) ||
                    Category(item) != plan.Category) return false;
                if (plan.FromStash[i])
                {
                    if (model.HasItem(item) || !model.MutableStash.Contains(item)) return false;
                }
                else if (!model.HasItem(item) || model.MutableStash.Contains(item)) return false;
            }

            for (var i = 0; i < plan.Items.Count; i++)
            {
                if (plan.FromStash[i]) model.MutableStash.Remove(plan.Items[i]);
                else model.RemoveItem(plan.Items[i]);
                model.AddToOrder(plan.Slot);
            }
            ReleaseMagnet();
            Refill(plan.Slot);
            CheckVictory();
            return true;
        }

        internal void CancelMagnetCollection(MagnetCollectionPlan plan)
        {
            if (plan == null || !ReferenceEquals(plan, pendingMagnet)) return;
            ReleaseMagnet();
        }

        private void ReleaseMagnet()
        {
            // Sample while reserved even if no frame updates ran during the effect.
            var resumeClock = magnetClockRequestedActive;
            UpdateClock(false);
            pendingMagnet = null;
            model.MagnetActive = false;
            UpdateClock(resumeClock);
        }
    }
}
