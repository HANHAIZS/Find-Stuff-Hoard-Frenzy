using System;
using System.Reflection;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
namespace ClutterHunt.Tests
{
    public sealed class StartupTransitionTests
    {
        private object previous; private Action<ClutterHuntApp> patch; private Gateway gateway;
        private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static|BindingFlags.NonPublic);
        [SetUp] public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);gateway=new Gateway();ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ISceneLoadingGateway>(gateway);};}
        [TearDown] public void Cleanup(){App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
        [Test] public void EditorPlayResetDropsPreviousLoadingSessionAndTestOverrides()
        {
            var before=ClutterHuntApp.Interface;
            Assert.That(StartOpening(),Is.True);
            var stale=gateway.Op.Callback;
            var oldMenu=before.GetModel<MenuModel>();
            Assert.That(oldMenu.Loading.Value,Is.True);
            typeof(ClutterHuntApp).GetMethod("ResetEditorPlaySession",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            Assert.That(App.GetValue(null),Is.Null);
            var cleanPatch=ClutterHuntApp.OnRegisterPatch;
            Assert.That(cleanPatch.GetInvocationList(),Has.Length.EqualTo(1));
            ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());
            var after=ClutterHuntApp.Interface;
            Assert.That(after,Is.Not.SameAs(before));
            Assert.That(after.GetModel<MenuModel>().Loading.Value,Is.False);
            Assert.That(after.GetSystem<MenuNavigationSystem>().PendingGeneration,Is.Zero);
            stale();
            Assert.That(after.GetModel<MenuModel>().Loading.Value,Is.False,"Previous session callbacks cannot affect the new session.");
        }
        private static bool StartOpening()
        {
            var type=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.StartGameCommand");
            Assert.That(type,Is.Not.Null,"Startup must load the menu through its project Command.");
            return ClutterHuntApp.Interface.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type));
        }
        private static void Tick(float t)=>ClutterHuntApp.Interface.SendCommand(new AdvanceSceneTransitionCommand(t));
        [Test] public void StartupWaitsForReadinessLoadsMenuWithoutChargeAndIgnoresDuplicates()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();var wallet=app.GetModel<WalletModel>();
            Assert.That(StartOpening(),Is.True);Assert.That(menu.Loading.Value&&menu.TransitionVisible.Value,Is.True);
            Assert.That(gateway.Scene,Is.EqualTo("MainMenu"));Assert.That(gateway.Op.AllowActivation,Is.False);
            Assert.That(wallet.Energy.Value,Is.EqualTo(5));Assert.That(StartOpening(),Is.False);
            Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand()),Is.False);Assert.That(gateway.Loads,Is.EqualTo(1));
            gateway.Op.Progress=.89f;Tick(10);Assert.That(menu.LoadingProgress.Value,Is.LessThan(1));Assert.That(gateway.Op.AllowActivation,Is.False);
            gateway.Op.Progress=.9f;Tick(1);Assert.That(menu.LoadingProgress.Value,Is.EqualTo(1));Assert.That(gateway.Op.AllowActivation,Is.False);
            Tick(.13f);Assert.That(gateway.Op.AllowActivation,Is.True);gateway.ActiveSceneName="MainMenu";gateway.Op.Finish();
            Assert.That(menu.Loading.Value||menu.TransitionVisible.Value,Is.False);Assert.That(wallet.Energy.Value,Is.EqualTo(5));
            Assert.That(StartOpening(),Is.False,"Startup entry is only available in its own scene.");
        }
        [Test] public void StartupFailureRetriesWithoutChargeAndStaleCallbacksCannotClearRetry()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();gateway.Available=false;
            Assert.That(StartOpening(),Is.False);Assert.That(menu.Loading.Value,Is.False);
            gateway.Available=true;gateway.Throw=true;Assert.That(StartOpening(),Is.False);Assert.That(menu.Loading.Value,Is.False);
            gateway.Throw=false;Assert.That(StartOpening(),Is.True);var old=gateway.Op;var stale=old.Callback;old.Finish();
            Assert.That(menu.Loading.Value,Is.False);Assert.That(menu.Notice.Value,Is.Not.Empty);Assert.That(StartOpening(),Is.True);
            stale();Assert.That(menu.Loading.Value,Is.True);app.SendCommand(new ReleaseSceneTransitionCommand());Assert.That(gateway.Op.AllowActivation,Is.True);
            gateway.ActiveSceneName="MainMenu";gateway.Op.Finish();Assert.That(menu.Loading.Value,Is.False);Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        }
        [Test] public void SkipOpeningReleasesAnimationHoldButWaitsForActualMenuWithoutAnotherLoadOrCharge()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();
            Assert.That(StartOpening(),Is.True);gateway.Op.Progress=.2f;
            var type=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.SkipStartupCommand");
            Assert.That(type,Is.Not.Null,"Startup skip must use its project Command and navigation owner.");
            Assert.That(app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type)),Is.True);
            Assert.That(gateway.Op.AllowActivation,Is.True);Assert.That(menu.Loading.Value,Is.True);
            Assert.That(menu.TransitionVisible.Value,Is.True);Assert.That(gateway.Loads,Is.EqualTo(1));
            Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
            gateway.ActiveSceneName="MainMenu";
            Assert.That(app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type)),Is.False);
            gateway.Op.Finish();Assert.That(menu.Loading.Value,Is.False);
            Assert.That(app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type)),Is.False);
        }
        private sealed class Gateway:ISceneLoadingGateway
        {
            public string ActiveSceneName{get;set;}="Startup";public bool Available=true,Throw;public int Loads;public string Scene;public Operation Op;
            public bool CanLoad(string scene)=>Available;
            public ISceneLoadingOperation Load(string scene,bool hold){Loads++;Scene=scene;if(Throw)throw new InvalidOperationException();return Op=new Operation{AllowActivation=!hold};}
        }
        private sealed class Operation:ISceneLoadingOperation
        {
            public float Progress{get;set;}public bool IsDone{get;private set;}public bool AllowActivation{get;set;}public event Action Completed;public Action Callback=>Completed;
            public void Finish(){IsDone=true;Completed?.Invoke();}
        }
    }
}
