#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using System.IO;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class SceneTransitionCapture
{
    private object previous;private Action<ClutterHuntApp> patch;private CaptureGateway gateway;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void Setup()
    {
        previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);gateway=new CaptureGateway();
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ISceneLoadingGateway>(gateway);};
    }
    [UnityTearDown]public IEnumerator Teardown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("TransitionCaptureCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    [UnityTest]public IEnumerator LoadingArtworkFitsBothPortraitViewports()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Path.Combine(Application.temporaryCachePath,"TransitionCaptures");Directory.CreateDirectory(folder);
        var frames=Path.Combine(folder,"AnimationFrames");Directory.CreateDirectory(frames);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Transition preview");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                gateway.ActiveSceneName="MainMenu";yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
                var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();var app=ClutterHuntApp.Interface;var model=app.GetModel<MenuModel>();
                menu.transform.Find("Content/Layers/Pages/SafeArea/PageContent/HomeContent/PlayButton").GetComponent<Button>().onClick.Invoke();
                var root=menu.transform.Find("Content/Layers/Blockers/Transition");var frame=(RectTransform)root.Find("ProgressFrame");
                var preparedUntil=Time.realtimeSinceStartup+10;while(ClutterHuntApp.Interface.GetSystem<MenuNavigationSystem>().PreparedContent==null&&Time.realtimeSinceStartup<preparedUntil)yield return null;
                Assert.That(gateway.Operation,Is.Not.Null);gateway.Operation.Progress=0.75f;
                if(viewport.x==720)
                {
                    for(var i=0;i<16;i++){ScreenCapture.CaptureScreenshot(Path.Combine(frames,"frame-"+i.ToString("000")+".png"));yield return new WaitForSecondsRealtime(0.05f);}
                }
                while(model.LoadingProgress.Value<0.75f)yield return null;yield return null;
                Canvas.ForceUpdateCanvases();
                foreach(var rect in new[]{(RectTransform)root.Find("Logo"),frame})
                {
                    var corners=new Vector3[4];rect.GetWorldCorners(corners);
                    foreach(var corner in corners){var pt=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(pt.x,Is.InRange(0f,Screen.width));Assert.That(pt.y,Is.InRange(0f,Screen.height));}
                }
                Assert.That(frame.Find("Percent").GetComponent<Text>().text,Is.EqualTo("75%"));
                var fill=(RectTransform)frame.Find("Track/Fill");Assert.That(fill.rect.width,Is.EqualTo(((RectTransform)fill.parent).rect.width*0.75f).Within(0.1f));
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Loading-"+viewport.x+"x"+viewport.y+".png"));for(var i=0;i<8;i++)yield return null;
                gateway.Operation.Progress=0.9f;
                if(viewport.x==720)
                {
                    for(var i=16;i<25;i++){ScreenCapture.CaptureScreenshot(Path.Combine(frames,"frame-"+i.ToString("000")+".png"));yield return new WaitForSecondsRealtime(0.05f);}
                }
                while(model.LoadingProgress.Value<1)yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Loading-Full-"+viewport.x+"x"+viewport.y+".png"));for(var i=0;i<8;i++)yield return null;
                Assert.That(frame.Find("Percent").GetComponent<Text>().text,Is.EqualTo("100%"));
                Assert.That(fill.rect.width,Is.EqualTo(((RectTransform)fill.parent).rect.width).Within(0.1f));
                gateway.ActiveSceneName="Gameplay";gateway.Operation.Finish();
                var nav=app.GetSystem<MenuNavigationSystem>();var content=nav.PreparedContent;
                app.SendCommand(new StartLevelCommand(content.Definition,1));app.SendCommand(new GameplayReadyCommand(nav.PendingGeneration));
                var cleanupUntil=Time.realtimeSinceStartup+10;while(model.Loading.Value&&Time.realtimeSinceStartup<cleanupUntil)yield return null;Assert.That(model.Loading.Value,Is.False);
            }
            finally
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});
            }
        }
    }
    private sealed class CaptureGateway:ISceneLoadingGateway
    {
        public string ActiveSceneName{get;set;}="MainMenu";public CaptureOperation Operation;
        public bool CanLoad(string scene)=>true;
        public ISceneLoadingOperation Load(string scene,bool hold){Operation=new CaptureOperation{AllowActivation=!hold};return Operation;}
    }
    private sealed class CaptureOperation:ISceneLoadingOperation
    {
        public float Progress{get;set;}public bool IsDone{get;private set;}public bool AllowActivation{get;set;}public event Action Completed;
        public void Finish(){IsDone=true;Completed?.Invoke();}
    }
}
#endif
