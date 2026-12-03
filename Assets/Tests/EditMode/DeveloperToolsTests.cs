#if UNITY_EDITOR
using System;
using System.Reflection;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class DeveloperToolsTests
    {
        private object previous;private Action<ClutterHuntApp> patch;private Gateway gateway;private Store store;
        private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        private static IArchitecture App=>ClutterHuntApp.Interface;
        [SetUp]public void Setup()
        {
            previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);gateway=new Gateway();store=new Store();
            ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(store);a.RegisterUtility<ISceneLoadingGateway>(gateway);a.RegisterUtility<ILevelPresentationProvider>(new EditLevelPresentationProvider());};
        }
        [TearDown]public void Cleanup(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
        private static bool Command(string name,params object[] args)
        {
            var type=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt."+name);
            Assert.That(type,Is.Not.Null,"Missing guarded developer command "+name);
            return App.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type,args));
        }
        private static bool Open(bool open=true)=>Command("SetDeveloperPanelOpenCommand",open);
        private static bool Act(string action,int level=0)
        {
            var type=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.DeveloperAction");Assert.That(type,Is.Not.Null);
            return Command("DeveloperActionCommand",Enum.Parse(type,action),level);
        }
        private void FinishLevel()
        {
            var nav=App.GetSystem<MenuNavigationSystem>();var content=nav.PreparedContent;gateway.ActiveSceneName="Gameplay";gateway.Operation.Finish();
            App.SendCommand(new StartLevelCommand(content.Definition,content.Presentation.levelId));App.SendCommand(new GameplayReadyCommand(nav.PendingGeneration));
        }
        [Test]public void GrantsPersistUseApprovedAmountsCapEnergyAndRejectNormalInputWhileOpen()
        {
            Assert.That(Open(),Is.True);Assert.That(Act("Coins"),Is.True);Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(2600));
            Assert.That(App.SendCommand<bool>(new SpendEnergyCommand()),Is.False);
            App.GetModel<WalletModel>().Energy.Value=4;Assert.That(Act("Energy"),Is.True);Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));Assert.That(Act("Energy"),Is.False);
            Assert.That(store.TryRead("clutter-hunt-wallet",out var raw),Is.True);Assert.That(raw,Does.Contain("2600"));
            App.GetModel<WalletModel>().Coins.Value=int.MaxValue;Assert.That(Act("Coins"),Is.False);Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(int.MaxValue));
        }
        [Test]public void LockedZeroEnergyJumpAndSameLevelRestartUseRealReadinessWithoutChargeOrUnlock()
        {
            var wallet=App.GetModel<WalletModel>();wallet.Energy.Value=0;Assert.That(Open(),Is.True);Assert.That(Act("PlayLevel",7),Is.True);Assert.That(Act("PlayLevel",2),Is.False);
            Assert.That(App.GetModel<LevelModel>().CurrentLevel,Is.Zero);Assert.That(gateway.LastScene,Is.EqualTo("Gameplay"));FinishLevel();
            var model=App.GetModel<LevelModel>();var generation=model.ReadyGeneration;Assert.That(model.CurrentLevel,Is.EqualTo(7));Assert.That(wallet.Energy.Value,Is.Zero);Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.Zero);
            Assert.That(Open(),Is.True);Assert.That(Act("Restart"),Is.True);FinishLevel();Assert.That(model.ReadyGeneration,Is.GreaterThan(generation));Assert.That(wallet.Energy.Value,Is.Zero);
        }
        [Test]public void WinCompletesBoardAndOrdersRecordsActualRatingAndCannotRepeat()
        {
            Assert.That(App.SendCommand<bool>(new OpenGameSceneCommand(1)),Is.True);FinishLevel();var model=App.GetModel<LevelModel>();
            typeof(LevelModel).GetProperty("TimeLimitSeconds").SetValue(model,1500d);
            typeof(LevelModel).GetProperty("ElapsedSeconds").SetValue(model,901d);Assert.That(Open(),Is.True);Assert.That(Act("Win"),Is.True);
            Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.RemainingCount,Is.Zero);Assert.That(model.Stash,Is.Empty);Assert.That(model.VictoryStars,Is.EqualTo(1));
            for(var slot=0;slot<model.OrderSlotCount;slot++)Assert.That(model.OrderAt(slot),Is.Null);
            Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.EqualTo(1));Assert.That(Open(),Is.True);Assert.That(Act("Win"),Is.False);
        }
        [Test]public void UnlockOpensLastLevelWithoutRegressingAnAlreadyCompletedFinalLevel()
        {
            Assert.That(Open(),Is.True);Assert.That(Act("UnlockAll"),Is.True);Assert.That(App.GetModel<ProgressModel>().PlayableLevel,Is.EqualTo(LevelCatalog.Count));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.EqualTo(LevelCatalog.Count-1));
            App.GetModel<ProgressModel>().CompletedThrough.Value=LevelCatalog.Count;Assert.That(Act("UnlockAll"),Is.True);Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.EqualTo(LevelCatalog.Count));
        }
        [Test]public void ResetRequiresConfirmationCancelPreservesDataAndConfirmedResetRemovesOldBackups()
        {
            Assert.That(Open(),Is.True);Act("Coins");Act("Coins");Act("UnlockAll");store.TryRead("clutter-hunt-wallet",out var original);
            Assert.That(Command("ConfirmDeveloperResetCommand",true),Is.False);Assert.That(Act("ResetSave"),Is.True);Assert.That(Command("ConfirmDeveloperResetCommand",false),Is.True);
            store.TryRead("clutter-hunt-wallet",out var afterCancel);Assert.That(afterCancel,Is.EqualTo(original));
            Assert.That(Act("ResetSave"),Is.True);Assert.That(Command("ConfirmDeveloperResetCommand",true),Is.True);
            Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1600));Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.Zero);Assert.That(App.GetModel<UserSettingsModel>().Music.Value,Is.True);
            foreach(var slot in new[]{"clutter-hunt-wallet","clutter-hunt-progress","clutter-hunt-settings"}){Assert.That(store.TryRead(slot,out _),Is.True);Assert.That(store.TryReadBackup(slot,out _),Is.False);}
            gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();Assert.That(App.GetModel<MenuModel>().Loading.Value,Is.False);
        }
        [Test]public void ResetWriteFailureRestoresPrimaryAndBackupAndDoesNotResetModels()
        {
            Assert.That(Open(),Is.True);Act("Coins");Act("Coins");Act("UnlockAll");store.TryRead("clutter-hunt-wallet",out var primary);store.TryReadBackup("clutter-hunt-wallet",out var backup);
            store.FailNextWalletWrite=true;Act("ResetSave");Assert.That(Command("ConfirmDeveloperResetCommand",true),Is.False);
            store.TryRead("clutter-hunt-wallet",out var restored);store.TryReadBackup("clutter-hunt-wallet",out var restoredBackup);
            Assert.That(restored,Is.EqualTo(primary));Assert.That(restoredBackup,Is.EqualTo(backup));Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(3600));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.EqualTo(LevelCatalog.Count-1));
            gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();Assert.That(App.GetModel<MenuModel>().Loading.Value,Is.False);Assert.That(App.GetModel<MenuModel>().Notice.Value,Does.Contain("reset"));
        }
        [Test]public void FailedNavigationNeverChargesUnlocksOrResetsStorage()
        {
            Assert.That(Open(),Is.True);Act("Coins");store.TryRead("clutter-hunt-wallet",out var original);
            gateway.Available=false;Assert.That(Act("PlayLevel",7),Is.False);Assert.That(Act("ResetSave"),Is.True);Assert.That(Command("ConfirmDeveloperResetCommand",true),Is.False);
            store.TryRead("clutter-hunt-wallet",out var after);Assert.That(after,Is.EqualTo(original));
            gateway.Available=true;gateway.ThrowOnLoad=true;Assert.That(Act("PlayLevel",7),Is.False);Assert.That(App.GetModel<MenuModel>().Loading.Value,Is.False);
            Assert.That(Act("ResetSave"),Is.True);Assert.That(Command("ConfirmDeveloperResetCommand",true),Is.False);store.TryRead("clutter-hunt-wallet",out after);Assert.That(after,Is.EqualTo(original));
            Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.Zero);
        }
        private sealed class Gateway:ISceneLoadingGateway
        {
            public string ActiveSceneName{get;set;}="MainMenu";public string LastScene;public Operation Operation;
            public bool Available=true,ThrowOnLoad;public bool CanLoad(string scene)=>Available;public ISceneLoadingOperation Load(string scene,bool hold){if(ThrowOnLoad)throw new InvalidOperationException("injected scene failure");LastScene=scene;return Operation=new Operation{AllowActivation=!hold};}
        }
        private sealed class Operation:ISceneLoadingOperation
        {
            public float Progress=>1;public bool IsDone{get;private set;}public bool AllowActivation{get;set;}public event Action Completed;public void Finish(){IsDone=true;Completed?.Invoke();}
        }
        private sealed class Store:ISaveStore
        {
            private readonly MemorySaveStore inner=new MemorySaveStore();public bool FailNextWalletWrite;
            public bool TryRead(string key,out string value)=>inner.TryRead(key,out value);public bool TryReadBackup(string key,out string value)=>inner.TryReadBackup(key,out value);
            public void Write(string key,string value){if(FailNextWalletWrite&&key=="clutter-hunt-wallet"){FailNextWalletWrite=false;throw new InvalidOperationException("injected write failure");}inner.Write(key,value);}
            public void Restore(string key,string value)=>inner.Restore(key,value);public void Delete(string key)=>inner.Delete(key);
        }
    }
}
#endif
