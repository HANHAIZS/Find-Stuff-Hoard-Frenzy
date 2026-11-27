#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class FirstLevelTutorialPlayModeTests
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model=>ClutterHuntApp.Interface.GetModel<LevelModel>();
    private static T Field<T>(string name)=>(T)typeof(FirstLevelView).GetField(name,Private).GetValue(View);
    private static Transform Guide=>View.transform.Find("Safe Area/Layers/Guides/First Level Tutorial");
    private static Vector2 ScreenPoint(RectTransform rect)=>RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
    private static void Click(Vector2 point)
    {
        Canvas.ForceUpdateCanvases();var data=new PointerEventData(EventSystem.current){position=point,pressPosition=point,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup()
    {
        Time.timeScale=1;var scene=SceneManager.GetActiveScene();var temp=SceneManager.CreateScene("Tutorial Cleanup");SceneManager.SetActiveScene(temp);
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static IEnumerator Ready()
    {
        yield return GameplayTestSupport.LoadLevel(1,true);yield return null;yield return null;
        Assert.That(Guide,Is.Not.Null,"First-level spotlight guide is missing.");Assert.That(Guide.gameObject.activeInHierarchy,Is.True);
    }
    private static IEnumerator Arrive()
    {
        var deadline=Time.realtimeSinceStartup+4;
        while(Field<bool>("busy")&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(Field<bool>("busy"),Is.False);yield return null;yield return null;
    }
    [UnityTest]public IEnumerator FourBallsAreGuidedInOrderAndOtherInputIsBlocked()
    {
        yield return Ready();var mask=Guide.Find("Mask").GetComponent<Graphic>();var images=Field<Image[]>("boardItems");
        var first=Field<int>("tutorialTarget");Assert.That(images[first].sprite.name,Is.EqualTo("236-6"));
        var sourcePoint=ScreenPoint(images[first].rectTransform);Assert.That(mask.Raycast(sourcePoint,null),Is.False);
        Assert.That(mask.Raycast(Vector2.one*2,null),Is.True,"The mask must cover the physical screen edges.");
        var levelSystem=ClutterHuntApp.Interface.GetSystem<LevelSystem>();
        var wrong=Enumerable.Range(0,images.Length).First(i=>Model.Definition.shapes[Model.Definition.placements[i].shape].category==422 && levelSystem.CanCollectItemAt(i,images[i].rectTransform.localPosition));
        var before=Model.RemainingCount;Click(ScreenPoint(images[wrong].rectTransform));yield return null;Assert.That(Model.RemainingCount,Is.EqualTo(before));
        var tray=Field<RectTransform>("storageTray");Click(ScreenPoint(tray));yield return null;Assert.That(Model.RemainingCount,Is.EqualTo(before));
        var targets=new HashSet<int>();Time.timeScale=0;
        for(var i=0;i<4;i++)
        {
            var target=Field<int>("tutorialTarget");Assert.That(targets.Add(target),Is.True);Assert.That(Model.Definition.shapes[Model.Definition.placements[target].shape].category,Is.EqualTo(236));
            Click(ScreenPoint(images[target].rectTransform));Assert.That(Model.HasItem(target),Is.False);yield return Arrive();
            if(i<3)Assert.That(Guide.gameObject.activeInHierarchy,Is.True);
        }
        Assert.That(Guide.gameObject.activeSelf,Is.False);Assert.That(Field<bool>("tutorialRunning"),Is.False);Assert.That(Model.Stash,Is.Empty);
        Assert.That(Model.RemainingCount,Is.EqualTo(before-4));
        Click(ScreenPoint(images[wrong].rectTransform));Assert.That(Model.RemainingCount,Is.EqualTo(before-5),"Ordinary collection resumes after four balls arrive.");yield return Arrive();
    }
    [UnityTest]public IEnumerator ArrowBobsVerticallyUnscaledAndModalsSuspendWithoutLosingProgress()
    {
        yield return Ready();Time.timeScale=0;var arrow=(RectTransform)Guide.Find("Mask/Arrow");var image=arrow.GetComponent<Image>();
        Assert.That(image.sprite,Is.Not.Null);Assert.That(image.raycastTarget,Is.False);var start=arrow.anchoredPosition;
        yield return new WaitForSecondsRealtime(.45f);Assert.That(arrow.anchoredPosition.x,Is.EqualTo(start.x).Within(.1f));Assert.That(Math.Abs(arrow.anchoredPosition.y-start.y),Is.GreaterThan(1f));
        var source=Field<Image[]>("boardItems")[Field<int>("tutorialTarget")].rectTransform;
        Assert.That(ScreenPoint(arrow).x,Is.EqualTo(ScreenPoint(source).x).Within(1f));Assert.That(ScreenPoint(arrow).y,Is.GreaterThan(ScreenPoint(source).y));
        var zoom=Field<Component>("portraitScale");var zoomValue=zoom.GetType().GetProperty("ZoomFactor",Private|BindingFlags.Public);var before=(float)zoomValue.GetValue(zoom);View.OnScroll(new PointerEventData(EventSystem.current){position=ScreenPoint(source),scrollDelta=Vector2.up*8});yield return new WaitForSecondsRealtime(.3f);Assert.That((float)zoomValue.GetValue(zoom),Is.EqualTo(before));
        var target=Field<int>("tutorialTarget");ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value=true;yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);
        ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value=false;yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);Assert.That(Field<int>("tutorialTarget"),Is.EqualTo(target));
        View.SendMessage("OnApplicationPause",true);yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);View.SendMessage("OnApplicationPause",false);yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
        View.enabled=false;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);View.enabled=true;yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
    }
    [UnityTest]public IEnumerator OwnerCancellationAdvancesToRemainingBallAndMissingTargetsReleaseGuide()
    {
        yield return Ready();var images=Field<Image[]>("boardItems");var first=Field<int>("tutorialTarget");
        Click(ScreenPoint(images[first].rectTransform));Assert.That(Field<bool>("busy"),Is.True);
        View.enabled=false;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);View.enabled=true;yield return null;yield return null;
        Assert.That(Field<int>("tutorialTarget"),Is.Not.EqualTo(first));Assert.That(Model.RemainingCount,Is.EqualTo(23));
        // Model commands remain authoritative; an external developer action cannot leave a stale blocker.
        var board=Field<RectTransform>("board");var level=ClutterHuntApp.Interface.GetSystem<LevelSystem>();
        foreach(var item in Enumerable.Range(0,images.Length).Where(i=>Model.HasItem(i)&&Model.Definition.shapes[Model.Definition.placements[i].shape].category==236).ToArray())
        {
            var local=(Vector2)board.InverseTransformPoint(images[item].rectTransform.position);Assert.That(level.CanCollectItemAt(item,local),Is.True);
            ClutterHuntApp.Interface.SendCommand(new PickLevelItemCommand(local));
        }
        yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);Assert.That(Field<bool>("tutorialRunning"),Is.False);
    }
    [UnityTest]public IEnumerator PortraitWindowsFollowNativeTargetsAndMaskCoversWholeScreen()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var directory="/private/tmp/first-level-tutorial";System.IO.Directory.CreateDirectory(directory);
        foreach(var viewport in new[]{new Vector2Int(1170,2532),new Vector2Int(1284,2778),new Vector2Int(1179,2556)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Tutorial verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Show();window.Focus();
                asm.GetType("UnityEditor.PlayModeView").GetMethod("SetFocus",BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(window,new object[]{true});
                window.Repaint();yield return Ready();yield return new WaitForSecondsRealtime(1.1f);for(var i=0;i<12;i++)yield return null;
                Assert.That(Screen.width,Is.EqualTo(viewport.x));Assert.That(Screen.height,Is.EqualTo(viewport.y));
                var mask=Guide.Find("Mask").GetComponent<Graphic>();var source=Field<Image[]>("boardItems")[Field<int>("tutorialTarget")].rectTransform;
                var sphere=ScreenPoint(source);Assert.That(mask.Raycast(sphere,null),Is.False);
                Assert.That(mask.Raycast(new Vector2(2,2),null)&&mask.Raycast(new Vector2(Screen.width-2,Screen.height-2),null),Is.True);
                var basket=ScreenPoint(Field<RectTransform[]>("orderBoxes")[Field<int>("tutorialBasket")]);
                var file=directory+"/guide-"+viewport.x+"x"+viewport.y+".png";if(System.IO.File.Exists(file))System.IO.File.Delete(file);
                ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                mask.enabled=false;var baseline=directory+"/baseline-"+viewport.x+"x"+viewport.y+".png";if(System.IO.File.Exists(baseline))System.IO.File.Delete(baseline);
                ScreenCapture.CaptureScreenshot(baseline);for(var i=0;i<120&&!System.IO.File.Exists(baseline);i++)yield return null;mask.enabled=true;
                var dark=new Texture2D(2,2);var light=new Texture2D(2,2);ImageConversion.LoadImage(dark,System.IO.File.ReadAllBytes(file));ImageConversion.LoadImage(light,System.IO.File.ReadAllBytes(baseline));
                var dp=dark.GetPixel(10,10);var lp=light.GetPixel(10,10);Assert.That(dp.linear.maxColorComponent,Is.LessThan(lp.linear.maxColorComponent*.5f));
                foreach(var point in new[]{sphere,basket})
                {var a=dark.GetPixel((int)point.x,(int)point.y);var b=light.GetPixel((int)point.x,(int)point.y);Assert.That(Vector3.Distance(new Vector3(a.r,a.g,a.b),new Vector3(b.r,b.g,b.b)),Is.LessThan(.12f),"Both targets must remain undimmed.");}
                UnityEngine.Object.Destroy(dark);UnityEngine.Object.Destroy(light);
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
    [UnityTest]public IEnumerator RestartAndEveryEntryShowGuideButLaterLevelsNeverDo()
    {
        yield return Ready();var images=Field<Image[]>("boardItems");Click(ScreenPoint(images[Field<int>("tutorialTarget")].rectTransform));yield return Arrive();
        Assert.That(Model.RemainingCount,Is.EqualTo(23));typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(View,null);yield return null;yield return null;
        Assert.That(Model.RemainingCount,Is.EqualTo(24));Assert.That(Guide.gameObject.activeSelf,Is.True);Assert.That(images[Field<int>("tutorialTarget")].sprite.name,Is.EqualTo("236-6"));
        ClutterHuntApp.Interface.GetModel<ProgressModel>().CompletedThrough.Value=7;
        yield return GameplayTestSupport.LoadLevel(2,true);yield return null;Assert.That(View.transform.Find("Safe Area/Layers/Guides/First Level Tutorial"),Is.Null);
        yield return GameplayTestSupport.LoadLevel(1,true);yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
    }
}
#endif
