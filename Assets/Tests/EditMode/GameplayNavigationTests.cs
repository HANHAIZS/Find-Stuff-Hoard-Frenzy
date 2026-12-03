using System;
using System.Reflection;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class GameplayNavigationTests
    {
        private object previous;private Action<ClutterHuntApp> patch;private Gateway gateway;private ContentProvider provider;
        private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        [SetUp]public void Setup()
        {
            previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);gateway=new Gateway();provider=new ContentProvider();
            ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ISceneLoadingGateway>(gateway);a.RegisterUtility<ILevelPresentationProvider>(provider);};
        }
        [TearDown]public void Teardown(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
        private static IArchitecture App=>ClutterHuntApp.Interface;
        private static MenuModel Menu=>App.GetModel<MenuModel>();
        private static LevelModel Level=>App.GetModel<LevelModel>();
        private static MenuNavigationSystem Nav=>App.GetSystem<MenuNavigationSystem>();
        private static int Energy=>App.GetModel<WalletModel>().Energy.Value;
        private static bool Open()=>App.SendCommand<bool>(new OpenGameSceneCommand(1));
        private void Prepare(){provider.Operation.Finish();}
        private void Ready(long generation)
        {App.SendCommand(new StartLevelCommand(provider.Operation.Content.Definition,1));App.SendCommand(new GameplayReadyCommand(generation));}
        private void Arrive(){gateway.ActiveSceneName="Gameplay";gateway.Operation.Finish();}
        [Test]public void SceneCompletionAloneMustNotDeclareGameplayReady()
        {
            Assert.That(Open(),Is.True);Assert.That(gateway.Loads,Is.Zero);Prepare();var ticket=Nav.PendingGeneration;
            Arrive();Assert.That(Menu.Loading.Value,Is.True);Assert.That(Level.CurrentLevel,Is.Zero);
            Ready(ticket);Assert.That(Menu.Loading.Value,Is.False);Assert.That(Level.CurrentLevel,Is.EqualTo(1));Assert.That(Level.ReadyGeneration,Is.EqualTo(ticket));Assert.That(Energy,Is.EqualTo(4));
        }
        [Test]public void ReadyBeforeSceneCompletionAndDuplicateOrWrongGenerationCannotCommitEarly()
        {
            Assert.That(Open(),Is.True);Prepare();gateway.ActiveSceneName="Gameplay";var ticket=Nav.PendingGeneration;
            Ready(ticket+1);gateway.Operation.Finish();Assert.That(Menu.Loading.Value,Is.True);Assert.That(Level.CurrentLevel,Is.Zero);
            Ready(ticket);Ready(ticket);Assert.That(Menu.Loading.Value,Is.False);Assert.That(Energy,Is.EqualTo(4));
            Assert.That(Open(),Is.True);Prepare();var second=Nav.PendingGeneration;Assert.That(second,Is.GreaterThan(ticket));
            gateway.ActiveSceneName="Gameplay";Ready(second);Assert.That(Menu.Loading.Value,Is.True);Assert.That(Level.ReadyGeneration,Is.EqualTo(ticket));
            gateway.Operation.Finish();Assert.That(Level.ReadyGeneration,Is.EqualTo(second));Assert.That(Menu.Loading.Value,Is.False);
        }
        [Test]public void MissingOrWrongContentRefundsExactlyOnceAndRetryIgnoresLateCompletion()
        {
            Assert.That(Open(),Is.True);var stale=provider.Operation;var callback=stale.Callback;
            stale.Error="missing";stale.Finish();Assert.That(Energy,Is.EqualTo(5));Assert.That(gateway.Loads,Is.Zero);Assert.That(Menu.Loading.Value,Is.False);Assert.That(stale.Disposals,Is.EqualTo(1));
            Assert.That(Open(),Is.True);callback();stale.Finish();Assert.That(Menu.Loading.Value,Is.True);Assert.That(Energy,Is.EqualTo(4));
            provider.Operation.Wrong=true;Prepare();Assert.That(Energy,Is.EqualTo(5));Assert.That(Menu.Loading.Value,Is.False);
        }
        [Test]public void PreparationFailureDuringGameplayKeepsOldRoundAndIdentity()
        {
            Assert.That(Open(),Is.True);Prepare();Arrive();Ready(Nav.PendingGeneration);var old=Level.Definition;var generation=Level.ReadyGeneration;
            Assert.That(Open(),Is.True);provider.Operation.Error="damaged";Prepare();
            Assert.That(gateway.Loads,Is.EqualTo(1));Assert.That(Level.CurrentLevel,Is.EqualTo(1));Assert.That(Level.Definition,Is.SameAs(old));Assert.That(Level.ReadyGeneration,Is.EqualTo(generation));Assert.That(Energy,Is.EqualTo(4));
        }
        [Test]public void TimeoutIgnoresBackgroundAndAbandonedSceneDrainsBeforeMenuRecovery()
        {
            Assert.That(Open(),Is.True);App.SendCommand(new AdvanceSceneTransitionCommand(60,false));Assert.That(Menu.Loading.Value,Is.True);
            Prepare();var stale=gateway.Operation;App.SendCommand(new AdvanceSceneTransitionCommand(31));
            Assert.That(Energy,Is.EqualTo(5));Assert.That(stale.AllowActivation,Is.True);Assert.That(Menu.Loading.Value,Is.True);Assert.That(Open(),Is.False);
            Arrive();Assert.That(gateway.LastScene,Is.EqualTo("MainMenu"));Assert.That(gateway.Loads,Is.EqualTo(2));
            gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();Assert.That(Menu.Loading.Value,Is.False);Assert.That(Level.CurrentLevel,Is.Zero);
            stale.Finish();Assert.That(Energy,Is.EqualTo(5));Assert.That(Menu.Loading.Value,Is.False);
        }
        [Test]public void InitializationFailureAfterActivationRefundsAndRecoversWithoutAcceptingStaleReady()
        {
            Assert.That(Open(),Is.True);Prepare();var ticket=Nav.PendingGeneration;Arrive();App.SendCommand(new GameplayFailedCommand(ticket));
            Assert.That(gateway.LastScene,Is.EqualTo("MainMenu"));Assert.That(Energy,Is.EqualTo(5));App.SendCommand(new GameplayReadyCommand(ticket));
            Assert.That(Menu.Loading.Value,Is.True);gateway.ActiveSceneName="MainMenu";gateway.Operation.Finish();Assert.That(Menu.Loading.Value,Is.False);Assert.That(Level.CurrentLevel,Is.Zero);
            Assert.That(Menu.Notice.Value,Is.Not.Null.And.Not.Empty,"Activated failure must explain recovery after menu readiness.");
        }
        [Test]public void ReentrantWalletObserverCannotChargeOrStartAnotherRequest()
        {
            var wallet=App.GetModel<WalletModel>();var reentered=false;var sub=wallet.Energy.Register(_=>reentered=Open());
            try{Assert.That(Open(),Is.True);Assert.That(reentered,Is.False);Assert.That(provider.Loads,Is.EqualTo(1));Assert.That(Energy,Is.EqualTo(4));Assert.That(Open(),Is.False);}
            finally{sub.UnRegister();}
        }
        [Test]public void OwnerReleaseBeforePreparationCompletesAlsoReleasesFutureSceneActivation()
        {
            Assert.That(Open(),Is.True);App.SendCommand(new ReleaseSceneTransitionCommand());Assert.That(gateway.Loads,Is.Zero);
            Prepare();Assert.That(gateway.Operation.AllowActivation,Is.True);Arrive();Ready(Nav.PendingGeneration);
            Assert.That(Menu.Loading.Value,Is.False);Assert.That(Energy,Is.EqualTo(4));
        }
        private sealed class Gateway:ISceneLoadingGateway
        {
            public string ActiveSceneName{get;set;}="MainMenu";public Operation Operation;public int Loads;public string LastScene;
            public bool CanLoad(string scene)=>true;
            public ISceneLoadingOperation Load(string scene,bool hold){Loads++;LastScene=scene;return Operation=new Operation{AllowActivation=!hold};}
        }
        private sealed class Operation:ISceneLoadingOperation
        {
            public float Progress=>1;public bool IsDone{get;private set;}public bool AllowActivation{get;set;}
            public event Action Completed;public void Finish(){IsDone=true;Completed?.Invoke();}
        }
        private sealed class ContentProvider:ILevelPresentationProvider
        {
            public Preparation Operation;public int Loads;
            public bool Contains(int level)=>level>=1&&level<=7;
            public ILevelPreparation Prepare(int level){Loads++;return Operation=new Preparation();}
            public ILevelResourceOperation CollectUnused()=>new Cleaned();
        }
        private sealed class Cleaned:ILevelResourceOperation
        {public float Progress=>1;public bool IsDone=>true;public event Action Completed{add{}remove{}}}
        private sealed class Preparation:ILevelPreparation
        {
            public bool Wrong;public int Disposals;public string Error{get;set;}public PreparedLevel Content{get;private set;}
            public bool IsDone{get;private set;}public float Progress=>IsDone?1:0;public event Action Completed;public Action Callback=>Completed;
            public void Finish()
            {
                IsDone=true;var asset=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel"+(Wrong?"02":"01"));
                Content=new PreparedLevel(asset,asset.Validate(Wrong?2:1));Completed?.Invoke();
            }
            public void Dispose(){Disposals++;Content=null;Completed=null;}
        }
    }
}
