using GameFoundation.Core;
using GameFoundation.Save;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed class ProgressModel : AbstractModel
    {
        public readonly BindableProperty<int> CompletedThrough = new BindableProperty<int>(0);
        public readonly BindableProperty<string> SaveNotice = new BindableProperty<string>(null);
        public int PlayableLevel => Mathf.Min(CompletedThrough.Value + 1, LevelCatalog.Count);
        internal ProgressRepository Repository { get; private set; }
        protected override void OnInit()
        {
            var store = this.GetUtility<ISaveStore>();
            var serializer = this.GetUtility<ISaveSerializer>();
            var clock = this.GetUtility<IFoundationClock>();
            Repository = new ProgressRepository(store, serializer, clock);
            CompletedThrough.Value = Repository.Load();
            SaveNotice.Value = Repository.Error;
        }
    }
}
