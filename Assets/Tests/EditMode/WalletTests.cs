using System;
using System.Reflection;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
namespace ClutterHunt.Tests
{
    public sealed class WalletTests
    {
        private sealed class Clock : IFoundationClock
        {
            public DateTimeOffset Now=new DateTimeOffset(2026,11,18,0,0,0,TimeSpan.Zero);
            public DateTimeOffset UtcNow=>Now;
            public float Realtime;
            public float RealtimeSinceStartup=>Realtime;
        }
        private object previous; private Action<ClutterHuntApp> previousPatch;
        private MemorySaveStore store;private ISaveStore injectedStore;private Clock clock;
        private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        private static Type T(string name)
        {
            var t=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt."+name);
            Assert.That(t,Is.Not.Null,"The wallet capability is missing: "+name);return t;
        }
        [SetUp] public void SetUp()
        {
            previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;
            store=new MemorySaveStore();injectedStore=store;clock=new Clock();Reset();
        }
        [TearDown] public void TearDown(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;}
        private void Reset()
        {
            AppField.SetValue(null,null);
            ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(injectedStore);a.RegisterUtility<IFoundationClock>(clock);};
        }
        private static object Model()=>typeof(IArchitecture).GetMethod("GetModel").MakeGenericMethod(T("WalletModel")).Invoke(ClutterHuntApp.Interface,null);
        private static int Balance(string name)
        {
            var b=T("WalletModel").GetField(name).GetValue(Model());return (int)b.GetType().GetProperty("Value").GetValue(b,null);
        }
        private static void Send(string command,params object[] args)
        {
            var c=(ICommand)Activator.CreateInstance(T(command),args);ClutterHuntApp.Interface.SendCommand(c);
        }
        private static void Add(string currency)=>Send("AddWalletBalanceCommand",Enum.Parse(T("WalletCurrency"),currency));
        private object Repo()=>Activator.CreateInstance(T("WalletRepository"),store,new JsonUtilitySaveSerializer(),clock);
        private void Seed(int coins,int energy,long next)
        {
            var repo=Repo();T("WalletRepository").GetMethod("Load").Invoke(repo,null);
            var data=Activator.CreateInstance(T("WalletSaveData"));
            T("WalletSaveData").GetField("coins").SetValue(data,coins);T("WalletSaveData").GetField("energy").SetValue(data,energy);
            T("WalletSaveData").GetField("nextEnergyAtTicks").SetValue(data,next);
            Assert.That(T("WalletRepository").GetMethod("Save").Invoke(repo,new[]{data}),Is.EqualTo(true));
        }
        private static LevelDefinition EnergyRound(bool stashFailure = false)
        {
            var placements = new LevelPlacement[stashFailure ? 7 : 1];
            for (var i = 0; i < placements.Length; i++)
                placements[i] = new LevelPlacement { shape = 0, position = new UnityEngine.Vector2(i * 100, 0), scale = UnityEngine.Vector2.one };
            return new LevelDefinition {
                shapes = new[] { new LevelShape { category = stashFailure ? 2 : 1, outline = new[] {
                    new UnityEngine.Vector2(-10,-10), new UnityEngine.Vector2(10,-10),
                    new UnityEngine.Vector2(10,10), new UnityEngine.Vector2(-10,10) } } },
                placements = placements, orders = new[] { new LevelOrder { category = 1, target = 1 } }
            };
        }
        [TestCase(3, 420)]
        [TestCase(5, 0)]
        public void VictoryReturnsOneImmediatelyOnceAndPersists(int initialEnergy, int remainingRecovery)
        {
            Seed(1600, initialEnergy, clock.Now.AddMinutes(7).UtcDateTime.Ticks);
            var app = ClutterHuntApp.Interface;
            Assert.That(Spend(), Is.True);
            app.SendCommand(new StartLevelCommand(EnergyRound(), 1));
            app.SendCommand(new PickLevelItemCommand(UnityEngine.Vector2.zero));
            Assert.That(app.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Won));
            Assert.That(Balance("Energy"), Is.EqualTo(initialEnergy), "Winning returns the entry energy before Continue.");
            Assert.That(app.GetSystem<WalletSystem>().SecondsUntilRecovery, Is.EqualTo(remainingRecovery));
            app.SendCommand(new PickLevelItemCommand(UnityEngine.Vector2.zero));
            typeof(LevelSystem).GetMethod("CheckVictory", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(app.GetSystem<LevelSystem>(), new object[] { true });
            Assert.That(Balance("Energy"), Is.EqualTo(initialEnergy), "Duplicate victory cannot return energy again.");
            Assert.That(Spend(), Is.True);
            app.SendCommand(new StartLevelCommand(EnergyRound(), 1));
            app.SendCommand(new PickLevelItemCommand(UnityEngine.Vector2.zero));
            Assert.That(Balance("Energy"), Is.EqualTo(initialEnergy), "A new round earns its own return.");
            Reset();
            Assert.That(Balance("Energy"), Is.EqualTo(initialEnergy));
            Assert.That(ClutterHuntApp.Interface.GetSystem<WalletSystem>().SecondsUntilRecovery, Is.EqualTo(remainingRecovery));
        }
        [Test] public void VictoryAfterNaturalRecoveryCannotExceedFive()
        {
            Assert.That(Spend(), Is.True);
            var app = ClutterHuntApp.Interface;
            app.SendCommand(new StartLevelCommand(EnergyRound(), 1));
            clock.Now = clock.Now.AddMinutes(15);
            app.SendCommand(new PickLevelItemCommand(UnityEngine.Vector2.zero));
            Assert.That(app.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Won));
            Assert.That(Balance("Energy"), Is.EqualTo(5));
            Assert.That(app.GetSystem<WalletSystem>().SecondsUntilRecovery, Is.Zero);
            Reset(); Assert.That(Balance("Energy"), Is.EqualTo(5));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void TimeoutAndStorageFailureKeepEntryEnergySpent(bool storageFailure)
        {
            Assert.That(Spend(), Is.True);
            var app = ClutterHuntApp.Interface;
            app.SendCommand(new StartLevelCommand(EnergyRound(storageFailure), 1));
            if (storageFailure)
                for (var i = 0; i < 7; i++) app.SendCommand(new PickLevelItemCommand(new UnityEngine.Vector2(i * 100, 0)));
            else { clock.Realtime = 900; app.SendCommand(new UpdateLevelClockCommand(true)); }
            Assert.That(app.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Failed));
            Assert.That(Balance("Energy"), Is.EqualTo(4));
            Reset(); Assert.That(Balance("Energy"), Is.EqualTo(4));
        }
        [Test] public void NaturalRecoveryWaitsFifteenMinutesAndRetainsOfflineRemainder()
        {
            Assert.That(Spend(),Is.True);
            clock.Now=clock.Now.AddMinutes(10);Send("RefreshWalletCommand");
            Assert.That(Balance("Energy"),Is.EqualTo(4),"Ten minutes must no longer recover a point.");
            clock.Now=clock.Now.AddMinutes(5);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(5));
            for(var i=0;i<5;i++)Assert.That(Spend(),Is.True);
            clock.Now=clock.Now.AddMinutes(31);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(2));
            Reset();Assert.That(Balance("Energy"),Is.EqualTo(2));
            Assert.That(ClutterHuntApp.Interface.GetSystem<WalletSystem>().SecondsUntilRecovery,Is.EqualTo(840));
        }
        [Test] public void ZeroEnergyPurchaseCosts900RefillsToFiveAndRejectsDuplicate()
        {
            for(var i=0;i<5;i++)Assert.That(Spend(),Is.True);
            Send("SetEnergyShortageOpenCommand",true);
            var bought=ClutterHuntApp.Interface.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(T("BuyEnergyCommand")));
            Assert.That(bought,Is.True);Assert.That(Balance("Coins"),Is.EqualTo(700));Assert.That(Balance("Energy"),Is.EqualTo(5));
            Assert.That(ClutterHuntApp.Interface.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(T("BuyEnergyCommand"))),Is.False);
            Reset();Assert.That(Balance("Coins"),Is.EqualTo(700));Assert.That(Balance("Energy"),Is.EqualTo(5));
        }
        [Test] public void InsufficientCoinsCannotBuyAndRecoveryKeepsExistingDeadline()
        {
            Seed(899,0,clock.Now.AddMinutes(7).UtcDateTime.Ticks);Model();Send("SetEnergyShortageOpenCommand",true);
            Assert.That(ClutterHuntApp.Interface.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(T("BuyEnergyCommand"))),Is.False);
            Assert.That(Balance("Coins"),Is.EqualTo(899));Assert.That(Balance("Energy"),Is.Zero);
            Assert.That(ClutterHuntApp.Interface.GetSystem<WalletSystem>().SecondsUntilRecovery,Is.EqualTo(420));
            clock.Now=clock.Now.AddMinutes(7);Send("RefreshWalletCommand");
            Assert.That(Balance("Energy"),Is.EqualTo(1));Assert.That(ClutterHuntApp.Interface.GetSystem<WalletSystem>().SecondsUntilRecovery,Is.EqualTo(900));
            Assert.That(ClutterHuntApp.Interface.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(T("BuyEnergyCommand"))),Is.False);
            Assert.That(Balance("Coins"),Is.EqualTo(899));
        }
        [Test] public void NewWalletStartsWith1600AndFiveAndCapsEnergy()
        {
            Assert.That(Balance("Coins"),Is.EqualTo(1600));Assert.That(Balance("Energy"),Is.EqualTo(5));
            Add("Coins");Add("Coins");Add("Energy");
            Assert.That(Balance("Coins"),Is.EqualTo(4800));Assert.That(Balance("Energy"),Is.EqualTo(5));
            Reset();Assert.That(Balance("Coins"),Is.EqualTo(4800));Assert.That(Balance("Energy"),Is.EqualTo(5));
        }
        [Test] public void PurchaseRequiresOwnModalAndRejectsLoadingAndCompetingGates()
        {
            for(var i=0;i<5;i++)Assert.That(Spend(),Is.True);
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();
            Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);
            Send("SetEnergyShortageOpenCommand",true);
            menu.Loading.Value=true;Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);menu.Loading.Value=false;
            menu.SettingsOpen.Value=true;Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);menu.SettingsOpen.Value=false;
            menu.ShopPurchaseOpen.Value=true;Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);menu.ShopPurchaseOpen.Value=false;
            menu.LevelQuitOpen.Value=true;Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);menu.LevelQuitOpen.Value=false;
            Add("Coins");Add("Energy");Assert.That(Spend(),Is.False);
            Assert.That(Balance("Coins"),Is.EqualTo(1600));Assert.That(Balance("Energy"),Is.Zero);
            Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.True);
            Assert.That(app.GetSystem<WalletSystem>().SecondsUntilRecovery,Is.Zero);
        }
        [Test] public void FailedPurchaseSaveRetriesWholeWalletWithoutAnotherCharge()
        {
            var failing=new FailingStore{Fail=false};injectedStore=failing;Reset();
            for(var i=0;i<5;i++)Assert.That(Spend(),Is.True);Send("SetEnergyShortageOpenCommand",true);
            failing.Fail=true;Assert.That(ClutterHuntApp.Interface.SendCommand<bool>(new BuyEnergyCommand()),Is.True);
            Assert.That(Balance("Coins"),Is.EqualTo(700));Assert.That(Balance("Energy"),Is.EqualTo(5));
            Assert.That(ClutterHuntApp.Interface.SendCommand<bool>(new BuyEnergyCommand()),Is.False);
            failing.Fail=false;Send("PersistWalletCommand");Reset();
            Assert.That(Balance("Coins"),Is.EqualTo(700));Assert.That(Balance("Energy"),Is.EqualTo(5));
            Assert.That(ClutterHuntApp.Interface.GetSystem<WalletSystem>().SecondsUntilRecovery,Is.Zero);
        }
        [TestCase(1)] [TestCase(3)] [TestCase(4)]
        public void ManualRefillAcceptsPartialEnergyAndFullNeverCharges(int energy)
        {
            Seed(2000,energy,clock.Now.AddMinutes(7).UtcDateTime.Ticks);var app=ClutterHuntApp.Interface;
            // Explicit manual opening supports any remaining energy, unlike zero-entry recovery.
            Send("SetEnergyShortageOpenCommand",true,true);
            Assert.That(app.GetModel<MenuModel>().EnergyShortageOpen.Value,Is.True);
            Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.True);
            Assert.That(Balance("Energy"),Is.EqualTo(5));Assert.That(Balance("Coins"),Is.EqualTo(1100));
            Assert.That(app.GetSystem<WalletSystem>().SecondsUntilRecovery,Is.Zero);
            Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);Reset();
            Assert.That(Balance("Energy"),Is.EqualTo(5));Assert.That(Balance("Coins"),Is.EqualTo(1100));
        }
        [Test] public void FullEnergyAndReentrantObserversCannotDoubleCharge()
        {
            Seed(3000,4,clock.Now.AddMinutes(7).UtcDateTime.Ticks);var app=ClutterHuntApp.Interface;
            Send("SetEnergyShortageOpenCommand",true,true);var reentered=true;
            var subscription=app.GetModel<WalletModel>().Coins.Register(_=>reentered=app.SendCommand<bool>(new BuyEnergyCommand()));
            Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.True);subscription.UnRegister();
            Assert.That(reentered,Is.False);Assert.That(Balance("Coins"),Is.EqualTo(2100));Assert.That(Balance("Energy"),Is.EqualTo(5));
            Assert.That(app.SendCommand<bool>(new BuyEnergyCommand()),Is.False);Assert.That(Balance("Coins"),Is.EqualTo(2100));
        }
        [Test] public void ManualEnergyAdditionKeepsPartialRecoveryAndStopsAtFull()
        {
            Seed(1600,2,clock.Now.AddMinutes(10).UtcDateTime.Ticks);
            Assert.That(Balance("Energy"),Is.EqualTo(2));clock.Now=clock.Now.AddMinutes(9);
            Add("Energy");Assert.That(Balance("Energy"),Is.EqualTo(3));
            Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(3));
            clock.Now=clock.Now.AddMinutes(1);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(4));
            Add("Energy");Assert.That(Balance("Energy"),Is.EqualTo(5));
            clock.Now=clock.Now.AddHours(5);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(5));
        }
        [Test] public void OfflineRecoveryHonorsLegacyDeadlineAndPreservesFifteenMinuteRemainder()
        {
            Seed(3200,1,clock.Now.AddMinutes(10).UtcDateTime.Ticks);
            clock.Now=clock.Now.AddMinutes(31);Assert.That(Balance("Energy"),Is.EqualTo(3));
            Assert.That(Balance("Coins"),Is.EqualTo(3200));Reset();Assert.That(Balance("Energy"),Is.EqualTo(3));
            clock.Now=clock.Now.AddMinutes(9);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(4));
            clock.Now=clock.Now.AddDays(1);Reset();Assert.That(Balance("Energy"),Is.EqualTo(5));
        }
        [Test] public void BackwardClockDoesNotGrantEnergyOrDelayMoreThanFifteenMinutes()
        {
            Seed(1600,3,clock.Now.AddHours(1).UtcDateTime.Ticks);
            Assert.That(Balance("Energy"),Is.EqualTo(3));
            clock.Now=clock.Now.AddMinutes(15);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(4));
        }
        private static bool Spend()=>ClutterHuntApp.Interface.SendCommand<bool>(
            (ICommand<bool>)Activator.CreateInstance(T("SpendEnergyCommand")));
        [Test] public void SpendingStopsAtZeroAndRecoveryDoesNotRestartOnEachSpend()
        {
            Assert.That(Spend(),Is.True);Assert.That(Balance("Energy"),Is.EqualTo(4));
            clock.Now=clock.Now.AddMinutes(5);Assert.That(Spend(),Is.True);
            clock.Now=clock.Now.AddMinutes(10);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(4));
            for(var i=0;i<4;i++)Assert.That(Spend(),Is.True);
            Assert.That(Spend(),Is.False);Assert.That(Balance("Energy"),Is.Zero);
            Reset();Assert.That(Balance("Energy"),Is.Zero);
            clock.Now=clock.Now.AddMinutes(15);Send("RefreshWalletCommand");Assert.That(Balance("Energy"),Is.EqualTo(1));
        }
        [Test] public void LoadingGateBlocksBothAdditionsAndSpend()
        {
            Model();ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value=true;
            Add("Coins");Assert.That(Spend(),Is.False);
            Assert.That(Balance("Coins"),Is.EqualTo(1600));Assert.That(Balance("Energy"),Is.EqualTo(5));
        }
        [Test] public void FutureVersionWithBackupIsKeptRatherThanOverwritten()
        {
            Seed(3200,3,clock.Now.AddMinutes(10).UtcDateTime.Ticks);
            var type=T("WalletSaveData");var data=Activator.CreateInstance(type);
            var generic=typeof(VersionedSaveService<>).MakeGenericType(type);
            var service=Activator.CreateInstance(generic,"clutter-hunt-wallet",99,store,new JsonUtilitySaveSerializer(),clock,null,null);
            generic.GetMethod("Save").Invoke(service,new[]{data});
            store.TryRead("clutter-hunt-wallet",out var before);
            Assert.That(Balance("Coins"),Is.EqualTo(1600));Add("Coins");
            store.TryRead("clutter-hunt-wallet",out var after);Assert.That(after,Is.EqualTo(before));
        }
        private sealed class FailingStore : ISaveStore
        {
            public readonly MemorySaveStore Inner=new MemorySaveStore();public bool Fail=true;
            public bool TryRead(string slot,out string value)=>Inner.TryRead(slot,out value);
            public bool TryReadBackup(string slot,out string value)=>Inner.TryReadBackup(slot,out value);
            public void Write(string slot,string value){if(Fail)throw new System.IO.IOException("Test write failure");Inner.Write(slot,value);}
            public void Restore(string slot,string value)=>Inner.Restore(slot,value);
            public void Delete(string slot)=>Inner.Delete(slot);
        }
        [Test] public void WriteFailureKeepsBalanceAndExplicitRetryPersistsIt()
        {
            var failing=new FailingStore();injectedStore=failing;Reset();
            Add("Coins");Assert.That(Balance("Coins"),Is.EqualTo(3200));
            failing.Fail=false;Send("PersistWalletCommand");Reset();
            Assert.That(Balance("Coins"),Is.EqualTo(3200));
        }
        private sealed class RepairFailureStore : ISaveStore
        {
            private readonly MemorySaveStore inner;public bool Fail=true;
            public RepairFailureStore(MemorySaveStore inner){this.inner=inner;}
            public bool TryRead(string slot,out string value)=>inner.TryRead(slot,out value);
            public bool TryReadBackup(string slot,out string value)=>inner.TryReadBackup(slot,out value);
            public void Write(string slot,string value){if(Fail)throw new System.IO.IOException("Read-only disk");inner.Write(slot,value);}
            public void Restore(string slot,string value){if(Fail)throw new System.IO.IOException("Read-only disk");inner.Restore(slot,value);}
            public void Delete(string slot)=>inner.Delete(slot);
        }
        [Test] public void BackupRepairWriteFailureKeepsRecoveredBalanceAndRetryPreservesBackup()
        {
            Seed(4800,5,0);store.Write("clutter-hunt-wallet","broken");
            store.TryReadBackup("clutter-hunt-wallet",out var backup);
            var failing=new RepairFailureStore(store);injectedStore=failing;Reset();
            Assert.That(Balance("Coins"),Is.EqualTo(4800));Assert.That(Balance("Energy"),Is.EqualTo(5));
            failing.Fail=false;Send("PersistWalletCommand");Reset();
            Assert.That(Balance("Coins"),Is.EqualTo(4800));
            store.TryReadBackup("clutter-hunt-wallet",out var after);Assert.That(after,Is.EqualTo(backup));
        }
        [Test] public void CorruptPrimaryRecoversWalletBackup()
        {
            Seed(3200,3,clock.Now.AddMinutes(10).UtcDateTime.Ticks);
            store.Write("clutter-hunt-wallet","broken");
            Assert.That(Balance("Coins"),Is.EqualTo(3200));Assert.That(Balance("Energy"),Is.EqualTo(3));
        }
    }
}
