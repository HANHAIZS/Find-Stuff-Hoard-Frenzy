using System;
using System.Reflection;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
namespace ClutterHunt.Tests
{
    public sealed class SceneTransitionTests
    {
        private object previous;private Action<ClutterHuntApp> patch;private Gateway gateway;
        private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        [SetUp]public void Setup()
        {
            previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);gateway=new Gateway();
            ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ISceneLoadingGateway>(gateway);a.RegisterUtility<ILevelPresentationProvider>(new EditLevelPresentationProvider());};
        }
        [TearDown]public void Teardown(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
        private static bool Open(int level=-1)=>ClutterHuntApp.Interface.SendCommand<bool>(new OpenGameSceneCommand(level));
        private static void Tick(float time)=>ClutterHuntApp.Interface.SendCommand(new AdvanceSceneTransitionCommand(time));
        [Test]public void ProgressWaitsForReadinessAndRenderedFullBarAndSpendsOnlyOnce()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();var wallet=app.GetModel<WalletModel>();
            Assert.That(Open(),Is.True);Assert.That(menu.TransitionVisible.Value,Is.True);Assert.That(menu.Loading.Value,Is.True);
            Assert.That(gateway.Operation.AllowActivation,Is.False);Assert.That(wallet.Energy.Value,Is.EqualTo(4));
            Assert.That(Open(),Is.False);Assert.That(gateway.Loads,Is.EqualTo(1));Assert.That(wallet.Energy.Value,Is.EqualTo(4));
            gateway.Operation.Progress=0.4f;Tick(0.1f);var value=menu.LoadingProgress.Value;Assert.That(value,Is.GreaterThan(0).And.LessThan(0.4f));
            gateway.Operation.Progress=0.1f;Tick(1);Assert.That(menu.LoadingProgress.Value,Is.GreaterThanOrEqualTo(value));
            gateway.Operation.Progress=0.89f;Tick(10);Assert.That(menu.LoadingProgress.Value,Is.LessThan(1));Assert.That(gateway.Operation.AllowActivation,Is.False);
            gateway.Operation.Progress=0.9f;Tick(1);Assert.That(menu.LoadingProgress.Value,Is.EqualTo(1));Assert.That(gateway.Operation.AllowActivation,Is.False);
            Tick(0.1f);Assert.That(gateway.Operation.AllowActivation,Is.False);Tick(0.03f);Assert.That(gateway.Operation.AllowActivation,Is.True);
            Arrive();Assert.That(menu.Loading.Value||menu.TransitionVisible.Value,Is.False);
            Assert.That(wallet.Energy.Value,Is.EqualTo(4));
        }
        [Test]public void StartFailureRefundsOnceAndRetryWorks()
        {
            var app=ClutterHuntApp.Interface;gateway.Throw=true;Assert.That(Open(),Is.False);
            Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);
            gateway.Throw=false;Assert.That(Open(),Is.True);Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(4));
        }
        [Test]public void FailedCompletionRefundsAndStaleCallbacksCannotClearRetry()
        {
            var app=ClutterHuntApp.Interface;Assert.That(Open(),Is.True);var old=gateway.Operation;var stale=old.Callback;
            old.Finish();Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
            Assert.That(Open(),Is.True);stale();old.Finish();
            Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.True);Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(4));
            Arrive();Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);
        }
        [Test]public void InvalidOrBlockedEntryDoesNotStartOperationOrCharge()
        {
            var app=ClutterHuntApp.Interface;gateway.Available=false;Assert.That(Open(),Is.False);
            gateway.Available=true;app.SendCommand(new SetSettingsOpenCommand(true));Assert.That(Open(),Is.False);
            Assert.That(gateway.Loads,Is.Zero);Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        }
        [Test]public void OwnerTeardownReleasesHeldOperationAndHomeUsesNoVisualDelay()
        {
            var app=ClutterHuntApp.Interface;Assert.That(Open(),Is.True);app.SendCommand(new ReleaseSceneTransitionCommand());
            Assert.That(gateway.Operation.AllowActivation,Is.True);Arrive();
            Assert.That(Open(0),Is.True);Assert.That(gateway.Operation.AllowActivation,Is.True);
            Assert.That(app.GetModel<MenuModel>().TransitionVisible.Value,Is.False);Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(4));
            gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();Assert.That(app.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Home));
        }
        [Test] public void ConfirmedQuitRequiresItsGateReturnsHomeOnceAndPreservesEnergy()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();var wallet=app.GetModel<WalletModel>();
            EnterGameplay();wallet.Energy.Value=2;
            Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.False);
            app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new SetLevelQuitOpenCommand(true));
            app.SendCommand(new SetSettingsOpenCommand(false));
            Assert.That(menu.LevelQuitOpen.Value,Is.True);
            Assert.That(Open(0),Is.False);Assert.That(Open(1),Is.False);
            app.SendCommand(new SelectMenuTabCommand(MenuTab.Shop));
            app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new SetShopPurchaseOpenCommand(true));
            app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Coins));
            Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.False);
            Assert.That(menu.Selected.Value,Is.EqualTo(MenuTab.Home));
            Assert.That(menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value,Is.False);
            Assert.That(wallet.Coins.Value,Is.EqualTo(1600));
            Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.True);
            Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.False);
            Assert.That(gateway.Loads,Is.EqualTo(1));Assert.That(menu.Loading.Value,Is.True);
            Assert.That(menu.TransitionVisible.Value,Is.False);Assert.That(wallet.Energy.Value,Is.EqualTo(2));
            gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();
            Assert.That(menu.LevelQuitOpen.Value||menu.Loading.Value,Is.False);
            Assert.That(wallet.Energy.Value,Is.EqualTo(2));
        }
        [Test] public void QuitLoadFailuresKeepConfirmationRetryableWithoutRefundOrCharge()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();var wallet=app.GetModel<WalletModel>();
            EnterGameplay();wallet.Energy.Value=1;
            app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new SetLevelQuitOpenCommand(true));app.SendCommand(new SetSettingsOpenCommand(false));
            gateway.Available=false;Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.False);
            Assert.That(menu.LevelQuitOpen.Value,Is.True);Assert.That(menu.Loading.Value,Is.False);
            gateway.Available=true;gateway.Throw=true;Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.False);
            Assert.That(menu.LevelQuitOpen.Value,Is.True);Assert.That(wallet.Energy.Value,Is.EqualTo(1));
            gateway.Throw=false;Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.True);
            gateway.Operation.Finish();
            Assert.That(menu.Loading.Value,Is.False);Assert.That(menu.LevelQuitOpen.Value,Is.True);
            Assert.That(wallet.Energy.Value,Is.EqualTo(1));Assert.That(menu.Notice.Value,Is.Not.Empty);
            Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.True);
            gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();
            Assert.That(menu.LevelQuitOpen.Value||menu.Loading.Value,Is.False);Assert.That(wallet.Energy.Value,Is.EqualTo(1));
        }
        [Test] public void QuitCannotNavigateFromMenuOrWithoutSettingsEntry()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();
            app.SendCommand(new SetLevelQuitOpenCommand(true));Assert.That(menu.LevelQuitOpen.Value,Is.False);
            app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new SetLevelQuitOpenCommand(true));app.SendCommand(new SetSettingsOpenCommand(false));
            Assert.That(app.SendCommand<bool>(new ConfirmLevelQuitCommand()),Is.False);Assert.That(gateway.Loads,Is.Zero);
            app.SendCommand(new SetLevelQuitOpenCommand(false));Assert.That(menu.LevelQuitOpen.Value,Is.False);
        }
        private void Arrive()
        {
            var app=ClutterHuntApp.Interface;var navigation=app.GetSystem<MenuNavigationSystem>();var content=navigation.PreparedContent;
            gateway.ActiveSceneName="Gameplay";gateway.Operation.Finish();
            app.SendCommand(new StartLevelCommand(content.Definition,content.Presentation.levelId));app.SendCommand(new GameplayReadyCommand(navigation.PendingGeneration));
        }
        private void EnterGameplay()
        {
            Assert.That(Open(1),Is.True);Arrive();gateway.Loads=0;
        }
        private sealed class Gateway:ISceneLoadingGateway
        {
            public string ActiveSceneName{get;set;}="MainMenu";public bool Available=true,Throw;public int Loads;public Operation Operation;
            public bool CanLoad(string scene)=>Available;
            public ISceneLoadingOperation Load(string scene,bool hold){Loads++;if(Throw)throw new InvalidOperationException();Operation=new Operation{AllowActivation=!hold};return Operation;}
        }
        private sealed class Operation:ISceneLoadingOperation
        {
            public float Progress{get;set;}public bool IsDone{get;private set;}public bool AllowActivation{get;set;}
            public event Action Completed;public Action Callback=>Completed;
            public void Finish(){IsDone=true;Completed?.Invoke();}
        }
    }
}
