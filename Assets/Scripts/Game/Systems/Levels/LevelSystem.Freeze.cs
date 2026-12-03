namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        public const float FreezeLaunchSeconds = 1.4f;
        public const float FreezeHoldSeconds = 60f;

        internal bool BeginTimeFreeze()
        {
            UpdateClock(clockRunning);
            if (!clockRunning || model.Status != LevelStatus.Playing || model.FreezeSecondsRemaining > 0) return false;
            model.FreezeSecondsRemaining = FreezeLaunchSeconds + FreezeHoldSeconds;
            return true;
        }

        internal void CancelTimeFreeze()
        {
            UpdateClock(clockRunning);
            model.FreezeSecondsRemaining = 0;
        }
    }
}
