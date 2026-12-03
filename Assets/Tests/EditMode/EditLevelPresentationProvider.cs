using System;
using UnityEngine;
namespace ClutterHunt.Tests
{
    // Synchronous authenticated content for scene-gateway unit tests; real Resources timing is tested in PlayMode.
    internal sealed class EditLevelPresentationProvider:ILevelPresentationProvider
    {
        public bool Contains(int level)=>level>=1&&level<=LevelCatalog.Count;
        public ILevelPreparation Prepare(int level)
        {
            var asset=Resources.Load<LevelPresentation>(Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey).KeyFor(level));
            return new Preparation{Content=new PreparedLevel(asset,asset.Validate(level))};
        }
        public ILevelResourceOperation CollectUnused()=>new Cleaned();
        private sealed class Preparation:ILevelPreparation
        {
            public PreparedLevel Content{get;set;}public string Error=>null;public float Progress=>1;public bool IsDone=>true;
            public event Action Completed{add{}remove{}}public void Dispose(){Content=null;}
        }
        private sealed class Cleaned:ILevelResourceOperation
        {public float Progress=>1;public bool IsDone=>true;public event Action Completed{add{}remove{}}}
    }
}
