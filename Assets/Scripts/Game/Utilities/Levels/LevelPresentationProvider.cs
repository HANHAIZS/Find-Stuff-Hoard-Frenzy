using System;
using System.Collections.Generic;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed class PreparedLevel
    {
        public LevelPresentation Presentation { get; }
        public LevelDefinition Definition { get; }
        public PreparedLevel(LevelPresentation presentation,LevelDefinition definition){Presentation=presentation;Definition=definition;}
    }
    public interface ILevelResourceOperation
    {
        float Progress { get; }
        bool IsDone { get; }
        event Action Completed;
    }
    // The operation owns its content lease, including after completion; Dispose is idempotent.
    public interface ILevelPreparation : ILevelResourceOperation,IDisposable
    {
        PreparedLevel Content { get; }
        string Error { get; }
    }
    public interface ILevelPresentationProvider : IUtility
    {
        bool Contains(int level);
        ILevelPreparation Prepare(int level);
        ILevelResourceOperation CollectUnused();
    }
    public sealed class ResourcesLevelPresentationProvider : ILevelPresentationProvider
    {
        private LevelPresentationCatalog catalog;
        private readonly Dictionary<LevelPresentation,int> leases=new Dictionary<LevelPresentation,int>();
        public int LeasedPresentationCount=>leases.Count;
        private string Key(int level)
        {
            if(catalog==null)catalog=Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey);
            if(catalog==null)throw new InvalidOperationException("Level catalog is missing.");
            return catalog.KeyFor(level);
        }
        public bool Contains(int level)
        {
            try {return level>=1 && level<=LevelCatalog.Count && !string.IsNullOrEmpty(Key(level));}
            catch(Exception){return false;}
        }
        public ILevelPreparation Prepare(int level)
        {
            var key=Key(level);if(string.IsNullOrEmpty(key))throw new InvalidOperationException("Unknown level.");
            return new Preparation(this,Resources.LoadAsync<LevelPresentation>(key),level);
        }
        public ILevelResourceOperation CollectUnused()=>new Cleanup(Resources.UnloadUnusedAssets());
        private void Retain(LevelPresentation asset)
        {leases.TryGetValue(asset,out var count);leases[asset]=count+1;}
        private void Release(LevelPresentation asset)
        {
            if(asset==null || !leases.TryGetValue(asset,out var count))return;
            if(count>1){leases[asset]=count-1;return;}
            leases.Remove(asset);Resources.UnloadAsset(asset);
        }
        private sealed class Preparation:ILevelPreparation
        {
            private readonly ResourcesLevelPresentationProvider owner;
            private ResourceRequest request;private readonly int level;
            private LevelPresentation leased;private bool disposed;
            public PreparedLevel Content{get;private set;}
            public string Error{get;private set;}
            public bool IsDone{get;private set;}
            public float Progress=>IsDone?1:request==null?0:request.progress;
            public event Action Completed;
            public Preparation(ResourcesLevelPresentationProvider owner,ResourceRequest request,int level)
            {
                this.owner=owner;this.request=request;this.level=level;
                request.completed+=Finish;if(request.isDone)Finish(request);
            }
            private void Finish(AsyncOperation operation)
            {
                if(IsDone)return;
                request.completed-=Finish;
                var asset=request.asset as LevelPresentation;
                request=null;
                try
                {
                    if(asset==null)throw new InvalidOperationException("Level presentation is missing.");
                    leased=asset;owner.Retain(asset);
                    if(!disposed)Content=new PreparedLevel(asset,asset.Validate(level));
                }
                catch(Exception error){Error=error.Message;Release();}
                IsDone=true;
                if(disposed){Release();Completed=null;return;}
                Completed?.Invoke();
            }
            private void Release(){Content=null;if(leased!=null){owner.Release(leased);leased=null;}}
            public void Dispose(){if(disposed)return;disposed=true;Completed=null;Release();}
        }
        private sealed class Cleanup:ILevelResourceOperation
        {
            private readonly AsyncOperation operation;
            public Cleanup(AsyncOperation operation){this.operation=operation;operation.completed+=_=>Completed?.Invoke();}
            public float Progress=>operation.progress;
            public bool IsDone=>operation.isDone;
            public event Action Completed;
        }
    }
}
