#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ClutterHunt;
public sealed class SharedGameplayPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){yield return SceneManager.LoadSceneAsync("MainMenu");AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    [UnityTest]public IEnumerator DestroyedLoadingOwnerStillTimesOutRefundsAndRestoresMenu()
    {
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ILevelPresentationProvider>(new NeverReadyProvider());};
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var app=ClutterHuntApp.Interface;app.GetSystem<MenuNavigationSystem>().ForegroundTimeoutSeconds=.2f;
        var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();
        view.transform.Find("Content/Layers/Pages/SafeArea/PageContent/HomeContent/PlayButton").GetComponent<Button>().onClick.Invoke();
        UnityEngine.Object.Destroy(view.gameObject);
        var deadline=Time.realtimeSinceStartup+2;
        while(app.GetModel<MenuModel>().Loading.Value&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False,"Timeout cannot depend on the destroyed scene UI.");
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        yield return GameplayTestSupport.WaitForMenuReady();
    }
    [UnityTest]public IEnumerator DestroyedGameplayOwnerStillTimesOutAndRefundsThePendingEntry()
    {
        var provider=new SwitchableProvider();
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ILevelPresentationProvider>(provider);};
        yield return GameplayTestSupport.LoadLevel(1);
        var app=ClutterHuntApp.Interface;app.GetSystem<MenuNavigationSystem>().ForegroundTimeoutSeconds=.2f;
        provider.Stall=true;Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand(1)),Is.True);
        UnityEngine.Object.Destroy(UnityEngine.Object.FindObjectOfType<FirstLevelView>().gameObject);
        var deadline=Time.realtimeSinceStartup+2;
        while(app.GetModel<MenuModel>().Loading.Value&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False,"Gameplay owner teardown must preserve the foreground timeout driver.");
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));yield return GameplayTestSupport.WaitForMenuReady();
        Assert.That(app.GetModel<LevelModel>().CurrentLevel,Is.Zero);
    }
    [UnityTest]public IEnumerator ActivatedInitializationFailureShowsItsReasonOnTheRecoveredMenu()
    {
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ILevelPresentationProvider>(new BrokenViewProvider());};
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();
        var old=UnityEngine.Object.FindObjectOfType<MainMenuView>();var oldId=old.GetInstanceID();
        old.transform.Find("Content/Layers/Pages/SafeArea/PageContent/HomeContent/PlayButton").GetComponent<Button>().onClick.Invoke();
        yield return GameplayTestSupport.WaitForMenuReady();
        var app=ClutterHuntApp.Interface;var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();
        Assert.That(menu.GetInstanceID(),Is.Not.EqualTo(oldId));Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        Assert.That(app.GetModel<MenuModel>().Notice.Value,Is.Not.Null.And.Not.Empty,"Recovery must retain a visible explanation.");
        var notice=(Text)typeof(MainMenuView).GetField("notice",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(menu);
        Assert.That(notice.text,Is.EqualTo(app.GetModel<MenuModel>().Notice.Value));Assert.That(notice.transform.parent.gameObject.activeInHierarchy,Is.True);
    }
    private sealed class SwitchableProvider:ILevelPresentationProvider
    {
        private readonly ResourcesLevelPresentationProvider inner=new ResourcesLevelPresentationProvider();public bool Stall;
        public bool Contains(int level)=>inner.Contains(level);
        public ILevelPreparation Prepare(int level)=>Stall?new NeverReadyProvider().Prepare(level):inner.Prepare(level);
        public ILevelResourceOperation CollectUnused()=>inner.CollectUnused();
    }
    private sealed class BrokenViewProvider:ILevelPresentationProvider
    {
        public bool Contains(int level)=>true;public ILevelPreparation Prepare(int level)=>new BrokenContent();
        public ILevelResourceOperation CollectUnused()=>null;
        private sealed class BrokenContent:ILevelPreparation
        {
            public PreparedLevel ContentValue=new PreparedLevel(Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel01"),null);
            public PreparedLevel Content=>ContentValue;public string Error=>null;public float Progress=>1;public bool IsDone=>true;
            public event Action Completed{add{}remove{}}public void Dispose(){ContentValue=null;}
        }
    }
    private sealed class NeverReadyProvider:ILevelPresentationProvider
    {
        public bool Contains(int level)=>true;public ILevelPreparation Prepare(int level)=>new Pending();
        public ILevelResourceOperation CollectUnused()=>null;
        private sealed class Pending:ILevelPreparation
        {
            public PreparedLevel Content=>null;public string Error=>null;public float Progress=>0;public bool IsDone=>false;
            public event Action Completed{add{}remove{}}public void Dispose(){}
        }
    }
    [UnityTest]public IEnumerator SharedScenePreparesShiftedCourtyardAndHorizontalLevelContent()
    {
        Assert.That(Application.CanStreamedLevelBeLoaded("Gameplay"),Is.True,"Shared Gameplay is not installed.");
        yield return GameplayTestSupport.LoadLevel(4);
        var model=ClutterHuntApp.Interface.GetModel<LevelModel>();var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Assert.That(model.Definition.title,Is.EqualTo("Courtyard Cleanup"));Assert.That(model.RemainingCount,Is.EqualTo(24));
        Assert.That(view.transform.Find("Study Background").GetComponent<RawImage>().texture.name,Is.EqualTo("Courtyard"));
        var first=model.ReadyGeneration;
        yield return GameplayTestSupport.LoadLevel(5);
        Assert.That(model.CurrentLevel,Is.EqualTo(5));Assert.That(model.ReadyGeneration,Is.GreaterThan(first));Assert.That(model.RemainingCount,Is.EqualTo(80));
        view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Assert.That(view.transform.Find("Study Background").GetComponent<RawImage>().material.name,Does.Contain("Level02"));
    }
}
#endif
