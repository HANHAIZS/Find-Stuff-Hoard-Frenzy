#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using GameFoundation.Core;
using GameFoundation.Save;
namespace ClutterHunt
{
    // Bridges only the three project save slots; no folder/PlayerPrefs deletion.
    internal static class DeveloperSaveTransaction
    {
        private static readonly string[] Slots={"clutter-hunt-progress","clutter-hunt-wallet","clutter-hunt-settings"};
        private sealed class Snapshot { public string Slot,Primary,Backup;public bool HasPrimary,HasBackup; }
        internal static bool Reset(ISaveStore store,ISaveSerializer serializer,IFoundationClock clock,out string error)
        {
            error=null;var snapshots=new List<Snapshot>();var touched=false;
            try
            {
                var stage=new MemorySaveStore();
                new VersionedSaveService<ProgressSaveData>(Slots[0],ProgressRepository.CurrentVersion,stage,serializer,clock,null).Save(new ProgressSaveData());
                new VersionedSaveService<WalletSaveData>(Slots[1],WalletRepository.CurrentVersion,stage,serializer,clock,null).Save(new WalletSaveData());
                new VersionedSaveService<UserSettingsData>(Slots[2],1,stage,serializer,clock,null).Save(new UserSettingsData());
                foreach(var slot in Slots)
                {
                    var snapshot=new Snapshot{Slot=slot};snapshot.HasPrimary=store.TryRead(slot,out snapshot.Primary);snapshot.HasBackup=store.TryReadBackup(slot,out snapshot.Backup);snapshots.Add(snapshot);
                }
                foreach(var slot in Slots)
                {
                    stage.TryRead(slot,out var value);touched=true;store.Delete(slot);store.Write(slot,value);
                }
                return true;
            }
            catch(Exception)
            {
                error="Unable to reset save. Existing data was kept.";
                if(touched)
                {
                    var rollbackFailed=false;
                    foreach(var snapshot in snapshots)
                    {
                        try
                        {
                            store.Delete(snapshot.Slot);
                            if(snapshot.HasBackup)store.Write(snapshot.Slot,snapshot.Backup);
                            if(snapshot.HasPrimary)store.Write(snapshot.Slot,snapshot.Primary);
                            else if(snapshot.HasBackup)store.Write(snapshot.Slot,snapshot.Backup);
                        }
                        catch(Exception){rollbackFailed=true;}
                    }
                    if(rollbackFailed)error="Unable to reset save or fully restore storage. In-memory data was kept; check storage and retry.";
                }
                return false;
            }
        }
    }
}
#endif
