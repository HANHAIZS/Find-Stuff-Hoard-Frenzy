using QFramework;
namespace ClutterHunt
{
    public sealed partial class ProgressSystem : AbstractSystem
    {
        private ProgressModel model;
        private bool pending;
        protected override void OnInit() { model = this.GetModel<ProgressModel>(); }
        internal void RecordVictory(int level)
        {
            if (level < 1 || level > LevelCatalog.Count || level <= model.CompletedThrough.Value) return;
            model.CompletedThrough.Value = level;
            pending = true;
            Persist();
        }
        internal void Persist()
        {
            if (!pending) return;
            pending = !model.Repository.Save(model.CompletedThrough.Value);
            model.SaveNotice.Value = model.Repository.Error;
        }
    }
}
