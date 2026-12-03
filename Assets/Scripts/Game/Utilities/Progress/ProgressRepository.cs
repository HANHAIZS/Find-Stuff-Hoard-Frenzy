using System;
using GameFoundation.Core;
using GameFoundation.Save;
namespace ClutterHunt
{
    public sealed class ProgressRepository
    {
        public const int CurrentVersion = 4;
        private readonly VersionedSaveService<ProgressSaveData> service;
        private readonly ISaveStore store;
        private readonly ISaveSerializer serializer;
        private bool writable;
        public string Error { get; private set; }
        public ProgressRepository(ISaveStore store, ISaveSerializer serializer, IFoundationClock clock)
        {
            this.store = store; this.serializer = serializer;
            service = new VersionedSaveService<ProgressSaveData>("clutter-hunt-progress", CurrentVersion,
                store, serializer, clock, null, new ISaveMigration[] { new NewLevelSetMigration(serializer),new Release101Migration(serializer),new HobbyRoomMigration(serializer) });
        }
        private sealed class NewLevelSetMigration : ISaveMigration
        {
            private readonly ISaveSerializer serializer;
            public int FromVersion => 1;
            public int ToVersion => 2;
            public NewLevelSetMigration(ISaveSerializer serializer) { this.serializer = serializer; }
            public string Migrate(string payload)
            {
                var previous = serializer.Deserialize<ProgressSaveData>(payload);
                if (previous == null || previous.completedThrough < 0 || previous.completedThrough > 100000)
                    throw new InvalidOperationException("Invalid legacy level progress.");
                // The user chose a fresh start for the inserted level set. Other slots are separate.
                return serializer.Serialize(new ProgressSaveData { completedThrough = 0 });
            }
        }
        private sealed class Release101Migration:ISaveMigration
        {
            private readonly ISaveSerializer serializer;
            public int FromVersion=>2;public int ToVersion=>3;
            public Release101Migration(ISaveSerializer serializer){this.serializer=serializer;}
            public string Migrate(string payload)
            {
                var data=serializer.Deserialize<ProgressSaveData>(payload);
                if(data==null||data.completedThrough<0||data.completedThrough>100000)throw new InvalidOperationException("Invalid progress.");
                return serializer.Serialize(new ProgressSaveData());
            }
        }
        private sealed class HobbyRoomMigration : ISaveMigration
        {
            private readonly ISaveSerializer serializer;
            public int FromVersion => 3;
            public int ToVersion => 4;
            public HobbyRoomMigration(ISaveSerializer serializer) { this.serializer=serializer; }
            public string Migrate(string payload)
            {
                var data=serializer.Deserialize<ProgressSaveData>(payload);
                if(data==null || data.completedThrough<0 || data.completedThrough>100000) throw new InvalidOperationException("Invalid progress.");
                if(data.completedThrough>=4) data.completedThrough++;
                return serializer.Serialize(data);
            }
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
                    if (envelope != null && envelope.Version > CurrentVersion)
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
