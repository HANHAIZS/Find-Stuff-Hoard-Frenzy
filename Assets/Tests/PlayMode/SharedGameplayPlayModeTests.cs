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
    [UnityTest]public IEnumerator SharedScenePreparesCorrectFirstAndHorizontalLevelContent()
    {
        Assert.That(Application.CanStreamedLevelBeLoaded("Gameplay"),Is.True,"Shared Gameplay is not installed.");
        yield return GameplayTestSupport.LoadLevel(1);
        var model=ClutterHuntApp.Interface.GetModel<LevelModel>();var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Assert.That(model.Definition.title,Is.EqualTo("Courtyard Cleanup"));Assert.That(model.RemainingCount,Is.EqualTo(24));
        Assert.That(view.transform.Find("Study Background").GetComponent<RawImage>().texture.name,Is.EqualTo("Courtyard"));
        var first=model.ReadyGeneration;
        yield return GameplayTestSupport.LoadLevel(2);
        Assert.That(model.CurrentLevel,Is.EqualTo(2));Assert.That(model.ReadyGeneration,Is.GreaterThan(first));Assert.That(model.RemainingCount,Is.EqualTo(80));
        view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Assert.That(view.transform.Find("Study Background").GetComponent<RawImage>().material.name,Does.Contain("Level02"));
    }
}
#endif
