using System.Collections.Generic;
namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        private FanReturnPlan pendingFan;
        private bool fanClockRequestedActive;
        internal FanReturnPlan BeginFanReturn()
        {
            if (pendingFan != null || model.FanActive || model.MagnetActive || model.SwapActive) return null;
            UpdateClock(clockRunning);
            if (!clockRunning || model.Definition == null || model.Status != LevelStatus.Playing) return null;
            var unique = new HashSet<int>();
            foreach (var item in model.Stash)
                if (item < 0 || item >= model.Definition.placements.Length || model.HasItem(item) || !unique.Add(item)) return null;
            pendingFan = new FanReturnPlan(model);
            model.FanActive = true;
            fanClockRequestedActive = true;
            clockRunning = false;
            return pendingFan;
        }
        internal bool CompleteFanReturn(FanReturnPlan plan)
        {
            if (plan == null || !ReferenceEquals(plan, pendingFan) || !model.FanActive || model.Status != LevelStatus.Playing ||
                !ReferenceEquals(plan.Definition, model.Definition) || model.Stash.Count != plan.StashSnapshot.Count) return false;
            // Validate the whole sequence and every source before restoring anything.
            for (var i = 0; i < plan.StashSnapshot.Count; i++)
            {
                var item = plan.StashSnapshot[i];
                if (model.Stash[i] != item || item < 0 || item >= model.Definition.placements.Length || model.HasItem(item)) return false;
            }
            model.MutableStash.RemoveRange(model.Stash.Count - plan.Items.Count, plan.Items.Count);
            foreach (var item in plan.Items) model.RestoreItem(item);
            ReleaseFanReturn();
            return true;
        }
        internal void CancelFanReturn(FanReturnPlan plan)
        {
            if (plan == null || !ReferenceEquals(plan, pendingFan)) return;
            ReleaseFanReturn();
        }
        private void ReleaseFanReturn()
        {
            var resumeClock = fanClockRequestedActive;
            UpdateClock(false);
            pendingFan = null;
            model.FanActive = false;
            UpdateClock(resumeClock);
        }
    }
}
