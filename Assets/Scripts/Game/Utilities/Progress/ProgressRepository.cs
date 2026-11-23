using System;
using GameFoundation.Core;
using GameFoundation.Save;
namespace ClutterHunt
{
    public sealed class ProgressRepository
    {
        private readonly VersionedSaveService<ProgressSaveData> service;
        private readonly ISaveStore store;
        private readonly ISaveSerializer serializer;
        private bool writable;
        public string Error { get; private set; }
        public ProgressRepository(ISaveStore store, ISaveSerializer serializer, IFoundationClock clock)
        {
            this.store = store; this.serializer = serializer;
            service = new VersionedSaveService<ProgressSaveData>("clutter-hunt-progress", 1,
                store, serializer, clock, null);
        }
        public int Load()
        {
            try
            {
                // Do not let the generic backup fallback replace a save from a newer application.
                if (store.TryRead("clutter-hunt-progress", out var raw))
                {
                    SaveEnvelope envelope = null;
                    try { envelope = serializer.Deserialize<SaveEnvelope>(raw); } catch (Exception) { }
                    if (envelope != null && envelope.Version > 1)
                    {
                        writable = false;
                        Error = "This save needs a newer game version. Your save was kept.";
                        return 0;
                    }
                }
                var result = service.Load();
                writable = result.Status == SaveLoadStatus.Missing ||
                    (result.IsSuccess && result.Value.completedThrough >= 0 && result.Value.completedThrough <= 100000);
                Error = writable ? null : "Progress could not be read. Your existing save was kept.";
                return result.IsSuccess && writable ? result.Value.completedThrough : 0;
            }
            catch (Exception)
            {
                writable = false;
                Error = "Progress could not be read. Your existing save was kept.";
                return 0;
            }
        }
        public bool Save(int completedThrough)
        {
            if (!writable || completedThrough < 0) return false;
            try
            {
                service.Save(new ProgressSaveData { completedThrough = completedThrough });
                Error = null;
                return true;
            }
            catch (Exception)
            {
                Error = "Progress could not be saved. Please try again.";
                return false;
            }
        }
    }
}
