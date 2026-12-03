#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class GameplayCountdownPlayModeTests
{
    private sealed class Clock:IFoundationClock
    {
        public float Now;
        public DateTimeOffset UtcNow=>new DateTimeOffset(2026,11,24,0,0,0,TimeSpan.Zero);
        public float RealtimeSinceStartup=>Now;
    }
    private object previous;private Action<ClutterHuntApp> patch;private Clock clock;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static IArchitecture App=>ClutterHuntApp.Interface;
    private static LevelModel Model=>App.GetModel<LevelModel>();
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static Transform Hud=>View.transform.Find("Safe Area/Layers/HUD/Gameplay Countdown");
    private static Text Timer=>Hud.Find("Time").GetComponent<Text>();
    private static TimeExpiredPopupView Popup=>UnityEngine.Object.FindObjectOfType<TimeExpiredPopupView>();
    [SetUp]public void Setup()
    {
        previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);clock=new Clock();
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IFoundationClock>(clock);};
    }
    [UnityTearDown]public IEnumerator Cleanup()
    {
        Time.timeScale=1;var old=SceneManager.GetActiveScene();var empty=SceneManager.CreateScene("CountdownCleanup_"+Guid.NewGuid().ToString("N"));SceneManager.SetActiveScene(empty);
        if(old.IsValid()&&old.isLoaded)yield return SceneManager.UnloadSceneAsync(old);
        var fade=UnityEngine.Object.FindObjectOfType<UiSceneFade>();if(fade!=null)UnityEngine.Object.Destroy(fade.gameObject);yield return null;
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private IEnumerator Load(int level=3)
    {
        yield return GameplayTestSupport.LoadLevel(level+3);for(var i=0;i<10;i++)yield return null;
        typeof(FirstLevelView).GetMethod("OnApplicationFocus",Private).Invoke(View,new object[]{true});
    }
    private static void Click(Transform target)
    {
        Canvas.ForceUpdateCanvases();Assert.That(target,Is.Not.Null);var rect=(RectTransform)target;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty,target.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(target.gameObject));
    }
    private IEnumerator Expire()
    {
        clock.Now+=901;yield return null;yield return new WaitForSecondsRealtime(.3f);Assert.That(Model.TimeExpired,Is.True);Assert.That(Popup,Is.Not.Null);
    }
    private static void MakePartialProgress()
    {
        var level=App.GetSystem<LevelSystem>();var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(level);
        var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(Model,null);
        var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);
        for(var item=bounds.Length-1;item>=0;item--)
        {
            if((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{item,remaining}))continue;
            var point=bounds[item].center;if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{point,remaining})!=item)continue;
            var pick=App.SendCommand(new PickLevelItemCommand(point));if(pick.Status!=PickupStatus.Order&&pick.Status!=PickupStatus.Stash)continue;
            typeof(FirstLevelView).GetMethod("RenderState",Private).Invoke(View,null);return;
        }
        Assert.Fail("Expected one uncovered fixture pickup.");
    }
    [UnityTest]public IEnumerator CountdownPausesExpiresAndPaidExtensionPreservesRoundAndBlocksDoubleClick()
    {
        yield return Load();Assert.That(Timer.text,Is.EqualTo("15:00"));MakePartialProgress();var before=Model.RemainingCount;var stash=Model.Stash.ToArray();var definition=Model.Definition;
        clock.Now=1.2f;yield return null;yield return null;Assert.That(Timer.text,Is.EqualTo("14:59"));
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(View,new object[]{true});clock.Now=5000;yield return null;
        Assert.That(Timer.text,Is.EqualTo("14:59"));typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(View,new object[]{false});
        typeof(FirstLevelView).GetField("busy",Private).SetValue(View,true);clock.Now+=901;yield return null;
        Assert.That(Model.TimeExpired,Is.True);Assert.That(Popup,Is.Null,"Finish an owned pickup flight before presenting timeout.");
        typeof(FirstLevelView).GetField("busy",Private).SetValue(View,false);yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Popup,Is.Not.Null);Assert.That(Timer.text,Is.EqualTo("00:00"));Assert.That(Model.Status,Is.EqualTo(LevelStatus.Failed));
        Assert.That(UnityEngine.Object.FindObjectOfType<StorageFullFailurePopupView>(),Is.Null);
        var popup=Popup;Assert.That(popup.transform.Find("PopupContent/Inset/Message").GetComponent<Text>().text,Is.EqualTo("Get 10 minutes to\nkeep playing!"));
        var coins=App.GetModel<WalletModel>().Coins.Value;var energy=App.GetModel<WalletModel>().Energy.Value;
        clock.Now+=1000;yield return null;Click(popup.transform.Find("PopupContent/Buy"));popup.transform.Find("PopupContent/Buy").GetComponent<Button>().onClick.Invoke();
        yield return new WaitForSecondsRealtime(.45f);Assert.That(Model.Status,Is.EqualTo(LevelStatus.Playing));Assert.That(Model.TimeExpired,Is.False);
        Assert.That(Timer.text,Is.EqualTo("10:00"));Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(coins-900));Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.EqualTo(energy));
        Assert.That(Model.Definition,Is.SameAs(definition));Assert.That(Model.RemainingCount,Is.EqualTo(before));Assert.That(Model.Stash,Is.EqualTo(stash));
        Assert.That(View.transform.Find("Safe Area/Layers/HUD").GetComponent<CanvasGroup>().interactable,Is.True);
        clock.Now+=1;yield return null;yield return null;Assert.That(Timer.text,Is.EqualTo("09:59"));
    }
    [UnityTest]public IEnumerator TimeoutReopensAfterOwnerDisableAndInsufficientBalanceNavigatesShop()
    {
        yield return Load();yield return Expire();var popup=Popup;var id=popup.GetInstanceID();View.enabled=false;yield return null;Assert.That(popup.IsOpen,Is.False);
        View.enabled=true;yield return new WaitForSecondsRealtime(.3f);Assert.That(Popup.GetInstanceID(),Is.EqualTo(id));
        var wallet=App.GetModel<WalletModel>();wallet.Coins.Value=899;var before=Model.RemainingCount;Click(popup.transform.Find("PopupContent/Buy"));
        yield return GameplayTestSupport.WaitForMenuReady();Assert.That(App.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Shop));Assert.That(wallet.Coins.Value,Is.EqualTo(899));
        Assert.That(Model.RemainingCount,Is.EqualTo(before));Assert.That(Model.Status,Is.EqualTo(LevelStatus.Failed));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.Zero);
    }
    [UnityTest]public IEnumerator ClosingTimeoutReturnsHomeAndMissingPopupOffersFailureFallbackWithoutCharge()
    {
        yield return Load();
        foreach(var key in new[]{"Prefabs/UI/MissingCountdownHudTest",SettingsPopupView.ResourceKey})
        {
            typeof(FirstLevelView).GetField("countdownHudResource",Private).SetValue(View,key);
            UnityEngine.Object.Destroy(Hud.gameObject);yield return null;typeof(FirstLevelView).GetMethod("BuildCountdownHud",Private).Invoke(View,null);
            yield return null;Assert.That(Timer.text,Is.EqualTo("15:00"));Assert.That(Hud.GetComponentsInChildren<Canvas>(true),Is.Empty);
        }
        typeof(FirstLevelView).GetField("timeExpiredResource",Private).SetValue(View,"Prefabs/UI/Popups/MissingCountdownTest");clock.Now=901;
        yield return new WaitForSecondsRealtime(.3f);Assert.That(Popup,Is.Null);var result=View.transform.Find("Safe Area/Layers/Popups/Result Modal");
        Assert.That(result.gameObject.activeSelf,Is.True);Assert.That(result.Find("PopupContent/Result Text").GetComponent<Text>().text,Is.EqualTo("Time's up!"));
        Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1600));
        typeof(FirstLevelView).GetField("timeExpiredResource",Private).SetValue(View,TimeExpiredPopupView.ResourceKey);
        View.enabled=false;yield return null;View.enabled=true;yield return new WaitForSecondsRealtime(.3f);Assert.That(Popup,Is.Not.Null);
        Click(Popup.transform.Find("PopupContent/Close"));yield return GameplayTestSupport.WaitForMenuReady();
        Assert.That(App.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Home));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.Zero);
    }
    [UnityTest]public IEnumerator TimeoutMatchesStorageFeedbackAndReturnsHomeThroughIllustratedTransition()
    {
        yield return Load();clock.Now+=901;yield return null;yield return null;
        var popup=Popup;Assert.That(popup,Is.Not.Null);
        Assert.That(popup.transform.Find("DimBackground").GetComponent<Image>().color.a,Is.EqualTo(.97f).Within(.001));
        var motion=popup.GetComponent<UiPopupMotion>();var min=motion.ScaleFactor;var peak=min;var until=Time.realtimeSinceStartup+.45f;
        while(Time.realtimeSinceStartup<until){min=Mathf.Min(min,motion.ScaleFactor);peak=Mathf.Max(peak,motion.ScaleFactor);yield return null;}
        Assert.That(min,Is.LessThan(.9f));Assert.That(peak,Is.GreaterThan(1.035f));
        var close=popup.transform.Find("PopupContent/Close");var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        ExecuteEvents.Execute(close.gameObject,pointer,ExecuteEvents.pointerDownHandler);yield return new WaitForSecondsRealtime(.075f);
        Assert.That(close.localScale.x,Is.LessThan(.92f));ExecuteEvents.Execute(close.gameObject,pointer,ExecuteEvents.pointerUpHandler);
        var coins=App.GetModel<WalletModel>().Coins.Value;Click(close);
        Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("Gameplay"));
        var illustrated=false;var coveredHome=false;until=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<until)
        {
            var fade=UnityEngine.Object.FindObjectOfType<UiSceneFade>();
            if(fade!=null)
            {
                illustrated|=fade.transform.Find("Transition/Background")!=null&&fade.Opacity>.1f;
                coveredHome|=SceneManager.GetActiveScene().name=="MainMenu"&&fade.Opacity>.95f;
            }
            if(SceneManager.GetActiveScene().name=="MainMenu"&&fade==null&&!App.GetModel<MenuModel>().Loading.Value)break;
            yield return null;
        }
        Assert.That(illustrated&&coveredHome,Is.True);Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));
        Assert.That(UnityEngine.Object.FindObjectOfType<UiSceneFade>(),Is.Null);Assert.That(Model.Status,Is.EqualTo(LevelStatus.Failed));
        Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(coins));
    }
    [UnityTest]public IEnumerator SevenLevelsUseCompactNonInteractiveHudAndPortraitCapturesFitSafeArea()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");var window=UnityEditor.EditorWindow.GetWindow(gameType);
        var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Countdown verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
                for(var level=1;level<=7;level++)
                {
                    yield return Load(level);Canvas.ForceUpdateCanvases();Assert.That(Timer.text,Is.EqualTo("15:00"));Assert.That(Timer.font.name,Is.EqualTo("MikadoBlack"));
                    Assert.That(Hud.GetComponentsInChildren<Canvas>(true),Is.Empty);Assert.That(Hud.GetComponentsInChildren<Graphic>(true).All(g=>!g.raycastTarget),Is.True);
                    var corners=new Vector3[4];((RectTransform)Hud).GetWorldCorners(corners);var safe=UnityEngine.Device.Screen.safeArea;
                    foreach(var c in corners){Assert.That(c.x,Is.InRange(safe.xMin-1,safe.xMax+1));Assert.That(c.y,Is.InRange(safe.yMin-1,safe.yMax+1));}
                    foreach(var name in new[]{"Order 1","Order 2","Order 3"})
                    {
                        var box=(RectTransform)Hud.parent.Find(name);var top=box.TransformPoint(new Vector2(0,box.rect.yMax)).y;
                        Assert.That(corners[0].y,Is.GreaterThan(top),"Countdown must stay above bins in level "+level);
                    }
                    if(level==1||level==7)
                    {
                        yield return new WaitForSecondsRealtime(3f);
                        System.IO.Directory.CreateDirectory("/private/tmp/gameplay-countdown");var file="/private/tmp/gameplay-countdown/Level"+level+"-"+viewport.x+"x"+viewport.y+".png";
                        if(System.IO.File.Exists(file))System.IO.File.Delete(file);ScreenCapture.CaptureScreenshot(file);for(var f=0;f<120&&!System.IO.File.Exists(file);f++)yield return null;
                    }
                }
                yield return Expire();System.IO.Directory.CreateDirectory("/private/tmp/gameplay-countdown");var popupFile="/private/tmp/gameplay-countdown/Timeout-"+viewport.x+"x"+viewport.y+".png";
                if(System.IO.File.Exists(popupFile))System.IO.File.Delete(popupFile);ScreenCapture.CaptureScreenshot(popupFile);for(var f=0;f<120&&!System.IO.File.Exists(popupFile);f++)yield return null;
                foreach(var text in Popup.GetComponentsInChildren<Text>(true)){Assert.That(text.font.name,Is.EqualTo("MikadoBlack"));Assert.That(text.cachedTextGenerator.vertexCount,Is.GreaterThan(0));}
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
