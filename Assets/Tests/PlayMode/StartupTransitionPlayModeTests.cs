#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class StartupTransitionPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private const string Evidence="/Users/zhangshuai/Documents/ChatGPT/Hunt/StartupTransitionUI";
    [SetUp]public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){var s=SceneManager.GetActiveScene();var clean=SceneManager.CreateScene("StartupTestCleanup");SceneManager.SetActiveScene(clean);if(s.IsValid()&&s.isLoaded)yield return SceneManager.UnloadSceneAsync(s);App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static void Click(Transform t)
    {
        var r=(RectTransform)t;var p=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(p,hits);Assert.That(hits,Is.Not.Empty,"Expected an actual UI hit: "+t.name);ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,p,ExecuteEvents.pointerClickHandler);
    }
    private static IEnumerator WaitScene(string name){Assert.That(name,Is.EqualTo("MainMenu"));yield return GameplayTestSupport.WaitForMenuReady();}
    [UnityTest]public IEnumerator RealStartupLoadsMenuWithoutChargeAndHomeDoesNotReplayIt()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Repaint();
        yield return SceneManager.LoadSceneAsync("Startup");
        var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();var wallet=app.GetModel<WalletModel>();
        var fullAt=-1f;var until=Time.realtimeSinceStartup+15;
        while(SceneManager.GetActiveScene().name=="Startup"&&Time.realtimeSinceStartup<until)
        {
            var view=UnityEngine.Object.FindObjectOfType<StartupView>();
            if(view!=null&&view.transform.Find("Content/Layers/Blockers/Transition/ProgressFrame/Percent").GetComponent<Text>().text=="100%"&&fullAt<0)fullAt=Time.realtimeSinceStartup;
            Assert.That(wallet.Energy.Value,Is.EqualTo(5));yield return null;
        }
        Assert.That(fullAt,Is.GreaterThan(0));Assert.That(Time.realtimeSinceStartup-fullAt,Is.GreaterThanOrEqualTo(.1f));
        yield return WaitScene("MainMenu");Assert.That(UnityEngine.Object.FindObjectOfType<StartupView>(),Is.Null);Assert.That(menu.Loading.Value,Is.False);
        Assert.That(wallet.Energy.Value,Is.EqualTo(5));Assert.That(UnityEngine.Object.FindObjectOfType<MainMenuView>(),Is.Not.Null);
        var root=UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;Click(root.Find("Content/Layers/Pages/SafeArea/PageContent/HomeContent/PlayButton"));
        Assert.That(root.Find("Content/Layers/Blockers/Transition/Background").GetComponent<Image>().sprite.name,Is.EqualTo("LevelBackground"));
        yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);Assert.That(wallet.Energy.Value,Is.EqualTo(4));
        Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand(0)),Is.True);yield return WaitScene("MainMenu");
        Assert.That(UnityEngine.Object.FindObjectOfType<StartupView>(),Is.Null);Assert.That(menu.Loading.Value||menu.TransitionVisible.Value,Is.False);Assert.That(wallet.Energy.Value,Is.EqualTo(4));
    }
    [UnityTest]public IEnumerator ColdLoadTimeBeforeBeginCannotSkipTheVisibleOpeningSweep()
    {
        var gateway=new Gateway{Available=false};
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ISceneLoadingGateway>(gateway);};
        yield return SceneManager.LoadSceneAsync("Startup");yield return null;
        var view=UnityEngine.Object.FindObjectOfType<StartupView>();view.enabled=false;
        var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();
        // A cold scene/texture load can make the preceding frame longer than the whole sweep.
        System.Threading.Thread.Sleep(1100);yield return null;
        Assert.That(Time.unscaledDeltaTime,Is.GreaterThan(.85f),"Fixture must reproduce a genuinely long preceding frame.");
        gateway.Available=true;
        typeof(StartupView).GetMethod("Begin",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
        gateway.Op.Progress=.9f;
        typeof(StartupView).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
        Assert.That(menu.LoadingProgress.Value,Is.LessThan(.1f),"Time spent before Begin must not skip the visible startup animation.");
        Assert.That(gateway.Op.AllowActivation,Is.False);
        var started=Time.realtimeSinceStartup;view.enabled=true;var intermediateFrames=0;
        while(menu.LoadingProgress.Value<1&&Time.realtimeSinceStartup-started<5)
        {
            if(menu.LoadingProgress.Value>0&&menu.LoadingProgress.Value<1)intermediateFrames++;
            yield return null;
        }
        Assert.That(menu.LoadingProgress.Value,Is.EqualTo(1));Assert.That(intermediateFrames,Is.GreaterThan(2));
        Assert.That(Time.realtimeSinceStartup-started,Is.GreaterThan(.75f));
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
    }
    [UnityTest]public IEnumerator StartupSkipButtonUsesRealPointerAndReachesMenuWithoutCharge()
    {
        yield return SceneManager.LoadSceneAsync("Startup");yield return null;
        var view=UnityEngine.Object.FindObjectOfType<StartupView>();Assert.That(view,Is.Not.Null);
        var button=view.transform.Find("Content/Layers/Blockers/Transition/Skip");
        Assert.That(button,Is.Not.Null,"The startup opening needs the requested top-right Skip control.");
        Canvas.ForceUpdateCanvases();
        var corners=new Vector3[4];((RectTransform)button).GetWorldCorners(corners);
        foreach(var point in corners){Assert.That(point.x,Is.InRange(0f,(float)Screen.width));Assert.That(point.y,Is.InRange(0f,(float)Screen.height));}
        Assert.That(button.GetComponent<Button>().interactable,Is.True);Click(button);
        yield return WaitScene("MainMenu");
        Assert.That(UnityEngine.Object.FindObjectOfType<StartupView>(),Is.Null);
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value,Is.False);
        Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
    }
    [UnityTest]public IEnumerator DestroyingStartupReleasesRealHeldActivation()
    {
        yield return SceneManager.LoadSceneAsync("Startup");yield return null;
        var view=UnityEngine.Object.FindObjectOfType<StartupView>();Assert.That(view,Is.Not.Null);Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value,Is.True);
        UnityEngine.Object.Destroy(view.gameObject);yield return null;yield return WaitScene("MainMenu");
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value,Is.False);Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
    }
    [UnityTest]public IEnumerator BothPresentationsFitPortraitAndStartupFailureCanRetry()
    {
        var gateway=new Gateway();ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ISceneLoadingGateway>(gateway);};
        var asm=typeof(Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        Directory.CreateDirectory(Evidence);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Opening verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                gateway.ActiveSceneName="Startup";gateway.Available=false;yield return SceneManager.LoadSceneAsync("Startup");for(var i=0;i<8;i++)yield return null;
                var view=UnityEngine.Object.FindObjectOfType<StartupView>();var root=view.transform.Find("Content/Layers/Blockers/Transition");var model=ClutterHuntApp.Interface.GetModel<MenuModel>();
                Assert.That(root.Find("Retry").gameObject.activeInHierarchy,Is.True);Assert.That(model.Loading.Value,Is.False);Assert.That(root.Find("FailureMessage").GetComponent<Text>().text,Is.Not.Empty);
                gateway.Available=true;Click(root.Find("Retry"));yield return null;Assert.That(model.Loading.Value,Is.True);Assert.That(root.Find("Retry").gameObject.activeSelf,Is.False);
                gateway.Op.Progress=.65f;var until=Time.realtimeSinceStartup+5;while(model.LoadingProgress.Value<.65f&&Time.realtimeSinceStartup<until)yield return null;
                Assert.That(model.LoadingProgress.Value,Is.EqualTo(.65f));yield return null;Canvas.ForceUpdateCanvases();CheckLayout(root,"Background");
                Assert.That(view.GetComponentsInChildren<Canvas>(true).Length,Is.EqualTo(1));
                yield return Capture("Startup-"+viewport.x+"x"+viewport.y+".png");
                gateway.Op.Progress=.9f;until=Time.realtimeSinceStartup+5;while(model.LoadingProgress.Value<1&&Time.realtimeSinceStartup<until)yield return null;Assert.That(model.LoadingProgress.Value,Is.EqualTo(1));
                gateway.ActiveSceneName="MainMenu";gateway.Op.Finish();yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
                var previousOperation=gateway.Op;var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();Click(menu.transform.Find("Content/Layers/Pages/SafeArea/PageContent/HomeContent/PlayButton"));
                until=Time.realtimeSinceStartup+5;while(ReferenceEquals(gateway.Op,previousOperation)&&Time.realtimeSinceStartup<until)yield return null;Assert.That(gateway.Op,Is.Not.SameAs(previousOperation));
                root=menu.transform.Find("Content/Layers/Blockers/Transition");Assert.That(root.gameObject.activeInHierarchy,Is.True);gateway.Op.Progress=.65f;
                until=Time.realtimeSinceStartup+5;while(model.LoadingProgress.Value<.65f&&Time.realtimeSinceStartup<until)yield return null;yield return null;Canvas.ForceUpdateCanvases();CheckLayout(root,"LevelBackground");
                yield return Capture("LevelEntry-"+viewport.x+"x"+viewport.y+".png");
                gateway.ActiveSceneName="Gameplay";gateway.Op.Finish();
                var nav=ClutterHuntApp.Interface.GetSystem<MenuNavigationSystem>();var content=nav.PreparedContent;
                ClutterHuntApp.Interface.SendCommand(new StartLevelCommand(content.Definition,1));ClutterHuntApp.Interface.SendCommand(new GameplayReadyCommand(nav.PendingGeneration));
                var cleanupUntil=Time.realtimeSinceStartup+10;while(model.Loading.Value&&Time.realtimeSinceStartup<cleanupUntil)yield return null;Assert.That(model.Loading.Value,Is.False);
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
    private static IEnumerator Capture(string name)
    {
        var file=Path.Combine(Evidence,name);if(File.Exists(file))File.Delete(file);ScreenCapture.CaptureScreenshot(file);
        var until=Time.realtimeSinceStartup+5;while(!File.Exists(file)&&Time.realtimeSinceStartup<until)yield return null;for(var i=0;i<3;i++)yield return null;
        Assert.That(File.Exists(file),Is.True);Assert.That(new FileInfo(file).Length,Is.GreaterThan(10000));
    }
    private static void CheckLayout(Transform root,string sprite)
    {
        var background=root.Find("Background").GetComponent<Image>();Assert.That(background.sprite.name,Is.EqualTo(sprite));
        var corners=new Vector3[4];background.rectTransform.GetWorldCorners(corners);var min=RectTransformUtility.WorldToScreenPoint(null,corners[0]);var max=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
        Assert.That(min.x,Is.LessThanOrEqualTo(1));Assert.That(min.y,Is.LessThanOrEqualTo(1));Assert.That(max.x,Is.GreaterThanOrEqualTo(Screen.width-1));Assert.That(max.y,Is.GreaterThanOrEqualTo(Screen.height-1));
        foreach(var child in new[]{"Logo","ProgressFrame"})
        {
            ((RectTransform)root.Find(child)).GetWorldCorners(corners);foreach(var corner in corners){var point=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(point.x,Is.InRange(0f,(float)Screen.width));Assert.That(point.y,Is.InRange(0f,(float)Screen.height));}
        }
        Assert.That(root.Find("ProgressFrame/Percent").GetComponent<Text>().text,Is.EqualTo("65%"));
        var p=new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*.1f,Screen.height*.5f)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(p,hits);Assert.That(hits,Is.Not.Empty);Assert.That(hits[0].gameObject,Is.SameAs(background.gameObject));
    }
    private sealed class Gateway:ISceneLoadingGateway
    {
        public string ActiveSceneName{get;set;}="Startup";public bool Available=true;public Operation Op;
        public bool CanLoad(string scene)=>Available;
        public ISceneLoadingOperation Load(string scene,bool hold)=>Op=new Operation{AllowActivation=!hold};
    }
    private sealed class Operation:ISceneLoadingOperation
    {
        public float Progress{get;set;}public bool IsDone{get;private set;}public bool AllowActivation{get;set;}public event Action Completed;
        public void Finish(){IsDone=true;Completed?.Invoke();}
    }
}
#endif
