#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
namespace ClutterHunt
{
    public sealed partial class ProgressSystem
    {
        internal bool DeveloperUnlockAll()
        {
            model.CompletedThrough.Value=Math.Max(model.CompletedThrough.Value,LevelCatalog.Count-1);pending=true;Persist();return !pending;
        }
        internal void DeveloperReload(){model.CompletedThrough.Value=model.Repository.Load();model.SaveNotice.Value=model.Repository.Error;pending=false;}
    }
}
#endif
