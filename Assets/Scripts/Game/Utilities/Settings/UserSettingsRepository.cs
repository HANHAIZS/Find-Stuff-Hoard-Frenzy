using System;
using GameFoundation.Core;
using GameFoundation.Save;
namespace ClutterHunt
{
    public sealed class UserSettingsRepository
    {
        private const string Slot="clutter-hunt-settings";
        private readonly RepairableStore store;
        private readonly ISaveSerializer serializer;
        private readonly VersionedSaveService<UserSettingsData> service;
        private bool writable;
        public string Error { get; private set; }
        public bool NeedsRepair=>store.NeedsRepair;
        public UserSettingsRepository(ISaveStore store,ISaveSerializer serializer,IFoundationClock clock)
        {
            this.store=new RepairableStore(store);this.serializer=serializer;
            service=new VersionedSaveService<UserSettingsData>(Slot,1,this.store,serializer,clock,null);
        }
        // Loading a valid backup must not lose it merely because repairing the primary is temporarily unwritable.
        private sealed class RepairableStore : ISaveStore
        {
            private readonly ISaveStore inner;
            public bool NeedsRepair { get; private set; }
            public RepairableStore(ISaveStore inner){this.inner=inner;}
            public bool TryRead(string slot,out string value)=>inner.TryRead(slot,out value);
            public bool TryReadBackup(string slot,out string value)=>inner.TryReadBackup(slot,out value);
            public void Write(string slot,string value)
            {
                if(NeedsRepair){inner.Restore(slot,value);NeedsRepair=false;}
                else inner.Write(slot,value);
            }
            public void Restore(string slot,string value)
            {
                try {inner.Restore(slot,value);NeedsRepair=false;}
                catch(Exception){NeedsRepair=true;}
            }
            public void Delete(string slot)=>inner.Delete(slot);
        }
        private static bool Valid(UserSettingsData data)=>data!=null;
        public UserSettingsData Load()
        {
            try
            {
                if(store.TryRead(Slot,out var raw))
                {
                    SaveEnvelope envelope=null;
                    try {envelope=serializer.Deserialize<SaveEnvelope>(raw);}catch(Exception){}
                    if(envelope!=null&&envelope.Version>1)
                    {
                        writable=false;Error="This settings needs a newer game version. Your save was kept.";
                        return new UserSettingsData();
                    }
                }
                var result=service.Load();
                writable=result.Status==SaveLoadStatus.Missing||(result.IsSuccess&&Valid(result.Value));
                Error=writable?(store.NeedsRepair?"Settings repair could not be saved. Please try again.":null):"Settings could not be read. Your existing save was kept.";
                return result.IsSuccess&&writable?result.Value:new UserSettingsData();
            }
            catch(Exception)
            {
                writable=false;Error="Settings could not be read. Your existing save was kept.";
                return new UserSettingsData();
            }
        }
        public bool Save(UserSettingsData data)
        {
            if(!writable||!Valid(data))return false;
            try {service.Save(data);Error=null;return true;}
            catch(Exception){Error="Settings could not be saved. Please try again.";return false;}
        }
    }
}
