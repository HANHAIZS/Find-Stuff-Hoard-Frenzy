namespace ClutterHunt
{
    public sealed partial class LevelSystem
    {
        public const int ExtraTimeCost=900,ExtraTimeSeconds=600;
        internal bool ExtendTime()
        {
            if(reviving||model.Definition==null||!model.TimeExpired||model.Status!=LevelStatus.Failed)return false;
            reviving=true;
            try
            {
                if(!wallet.TrySpendCoins(ExtraTimeCost))return false;
                model.TimeLimitSeconds+=ExtraTimeSeconds;model.TimeExpired=false;model.Status=LevelStatus.Playing;
                clockCheckpoint=clock.RealtimeSinceStartup;clockRunning=false;
                return true;
            }
            finally{reviving=false;}
        }
    }
}
