#if UNITY_EDITOR
using System;
using System.Collections;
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
public sealed class LevelViewportPlayModeTests
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model=>ClutterHuntApp.Interface.GetModel<LevelModel>();
    private static RectTransform Board=>(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(View);
    private static RectTransform Room=>(RectTransform)Board.parent;
    private static object Layout=>typeof(FirstLevelView).GetField("portraitScale",Private).GetValue(View);
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){yield return SceneManager.LoadSceneAsync("MainMenu");FirstLevelView.EditorPreviewLevel=1;AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static IEnumerator Load(int n){yield return GameplayTestSupport.LoadLevel(n+3);yield return new WaitForSecondsRealtime(.4f);}
    private static PointerEventData Pointer(Vector2 p)=>new PointerEventData(EventSystem.current){pointerId=-1,position=p,pressPosition=p,button=PointerEventData.InputButton.Left,eligibleForClick=true};
    private static Vector2 Focus=>RectTransformUtility.WorldToScreenPoint(null,Board.TransformPoint(new Vector2(0,-100)));
    private static void Contacts(params ViewportContact[] contacts)
    {var m=typeof(FirstLevelView).GetMethod("ProcessViewportContacts",Private);Assert.That(m,Is.Not.Null,"Gameplay needs the real contact adapter used by raw touch input.");m.Invoke(View,new object[]{contacts});}
    private static ViewportContact C(int id,Vector2 point,TouchPhase phase=TouchPhase.Moved)=>new ViewportContact(id,point,phase);
    private static string Diagnostic(Vector2 p)
    {
        var type=typeof(FirstLevelView);var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();var l=Layout.GetType();
        var text="point="+p+" canInteract="+type.GetProperty("ViewportCanInteract",Private).GetValue(View,null)+" blocked="+type.GetProperty("ViewportPointerBlocked",Private).GetValue(View,null)+" canUse="+type.GetMethod("CanUseBoard",Private).Invoke(View,new object[]{p,null})+" contacts="+Input.touchCount+" status="+Model.Status+" settings="+menu.SettingsOpen.Value+" loading="+menu.Loading.Value+" busy="+type.GetField("busy",Private).GetValue(View)+" room="+Room.localScale+" board="+Board.anchoredPosition+" pages="+((RectTransform)Board.parent.parent).rect+" bg="+View.transform.Find("Study Background").GetComponent<RawImage>().rectTransform.rect+" zoom="+l.GetProperty("ZoomFactor",Private).GetValue(Layout,null)+" target="+l.GetProperty("ZoomTarget",Private).GetValue(Layout,null);
        return text;
    }
    private static void Wheel(Vector2 p,float delta)
    {var scroll=(object)View as IScrollHandler;Assert.That(scroll,Is.Not.Null,"Editor wheel zoom must reach the existing gameplay view.");var e=Pointer(p);e.scrollDelta=new Vector2(0,delta);scroll.OnScroll(e);}
    private static IEnumerator Capture(string name)
    {
        var dir="/private/tmp/level-viewport";System.IO.Directory.CreateDirectory(dir);var path=dir+"/"+name+"-"+Guid.NewGuid().ToString("N")+".png";
        ScreenCapture.CaptureScreenshot(path);for(var i=0;i<120&&!System.IO.File.Exists(path);i++)yield return null;
        Assert.That(System.IO.File.Exists(path),Is.True);System.IO.File.WriteAllText(dir+"/"+name+"-latest.txt",path);
    }
    private static void CheckBackground()
    {
        var bg=View.transform.Find("Study Background").GetComponent<RawImage>();
        var screen=bg.rectTransform.rect.center+new Vector2(15,-25);var world=bg.rectTransform.TransformPoint(screen);
        var local=Board.InverseTransformPoint(world);var t=Rect.PointToNormalized(bg.rectTransform.rect,screen);
        var uv=bg.uvRect.min+Vector2.Scale(bg.uvRect.size,t);var expected=Vector2.one*.5f+new Vector2(local.x/bg.texture.width,local.y/bg.texture.height);
        Assert.That(Vector2.Distance(uv,expected),Is.LessThan(.0002f),"Background/decor and item coordinates must zoom as one view.");
    }
    private static Vector2 PickablePoint()
    {
        var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(ClutterHuntApp.Interface.GetSystem<LevelSystem>());
        var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(Model,null);
        for(var i=Model.Definition.placements.Length-1;i>=0;i--)
        {
            if(!Model.HasItem(i))continue;var p=Model.Definition.placements[i].position;var screen=RectTransformUtility.WorldToScreenPoint(null,Board.TransformPoint(p));
            if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(View,new object[]{screen,null}))continue;
            if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{p,remaining})!=i)continue;
            if((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{i,remaining}))continue;
            return screen;
        }
        Assert.Fail("Need a visible collectable item.");return Vector2.zero;
    }
    [UnityTest]public IEnumerator WheelSmoothlyScalesSceneWithFixedHudAndResetAcrossBothRoomTypes()
    {
        foreach(var level in new[]{1,2,7})
        {
            yield return Load(level);yield return Capture("Level"+level+"-default");var scale=Room.localScale;var hud=(RectTransform)View.transform.Find("Safe Area/Layers/HUD");var hudPos=hud.position;var hudScale=hud.lossyScale;var focus=Focus;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Board,focus,null,out var anchored);
            Wheel(focus,4);Assert.That(Room.localScale.x,Is.EqualTo(scale.x).Within(.0001f),"Zoom must not jump instantly.");
            yield return new WaitForSecondsRealtime(.55f);Assert.That(Room.localScale.x/scale.x,Is.InRange(1.5f,1.7f),Diagnostic(focus));
            Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null,Board.TransformPoint(anchored)),focus),Is.LessThan(2));CheckBackground();yield return Capture("Level"+level+"-zoom");
            Assert.That(hud.position,Is.EqualTo(hudPos));Assert.That(hud.lossyScale,Is.EqualTo(hudScale));
            Wheel(focus,100);yield return new WaitForSecondsRealtime(.65f);Assert.That(Room.localScale.x/scale.x,Is.EqualTo(2).Within(.005f));
            Layout.GetType().GetMethod("PanTo",Private).Invoke(Layout,new object[]{100000f});var limit=(float)Layout.GetType().GetField("panLimit",Private).GetValue(Layout);Assert.That(Board.anchoredPosition.x,Is.EqualTo(limit).Within(.001f));CheckBackground();
            Wheel(focus,-100);yield return new WaitForSecondsRealtime(.75f);Assert.That(Room.localScale.x/scale.x,Is.EqualTo(1f).Within(.005f),"Wheel zoom must stop at the default 1x size.");CheckBackground();
            var background=View.transform.Find("Study Background").GetComponent<RawImage>();
            Assert.That(background.rectTransform.rect.size,Is.EqualTo(((RectTransform)Board.parent.parent).rect.size),"At minimum zoom the original full-screen background stays filled.");
            Assert.That(hud.position,Is.EqualTo(hudPos));Assert.That(hud.lossyScale,Is.EqualTo(hudScale));yield return Capture("Level"+level+"-minimum");
            typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(View,null);yield return null;Assert.That(Room.localScale.x,Is.EqualTo(scale.x).Within(.001f));Assert.That(Board.anchoredPosition,Is.EqualTo(Vector2.zero));
        }
    }
    [UnityTest]public IEnumerator PinchCancelsPanIgnoresPairTranslationAndRequiresAllUpBeforeClick()
    {
        yield return Load(2);var focus=Focus;var drag=Pointer(focus);View.OnBeginDrag(drag);drag.position+=Vector2.right*60;View.OnDrag(drag);var pan=Board.anchoredPosition;
        var a=focus+Vector2.left*60;var b=focus+Vector2.right*60;var scale=Room.localScale;
        Contacts(C(9,a,TouchPhase.Began));Contacts(C(9,a),C(3,b,TouchPhase.Began));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Board,focus,null,out var anchor);
        Contacts(C(9,a+Vector2.up*25+Vector2.right*30),C(3,b+Vector2.up*25+Vector2.right*30));yield return new WaitForSecondsRealtime(.2f);
        Assert.That(Room.localScale,Is.EqualTo(scale));Assert.That(Board.anchoredPosition,Is.EqualTo(pan));
        Contacts(C(99,focus+Vector2.up*100,TouchPhase.Began),C(3,focus+Vector2.right*120),C(9,focus+Vector2.left*120));yield return new WaitForSecondsRealtime(.6f);
        Assert.That(Room.localScale.x/scale.x,Is.EqualTo(2).Within(.01f));Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null,Board.TransformPoint(anchor)),focus),Is.LessThan(2));CheckBackground();
        Contacts(C(9,focus+Vector2.left*15),C(3,focus+Vector2.right*15));yield return new WaitForSecondsRealtime(.7f);
        Assert.That(Room.localScale.x/scale.x,Is.EqualTo(1f).Within(.005f),"Pinch zoom must stop at the default 1x size.");
        Contacts(C(9,focus,TouchPhase.Ended),C(3,b));var after=Board.anchoredPosition;var count=Model.RemainingCount;
        var point=PickablePoint();var data=Pointer(point);View.OnBeginDrag(data);data.position+=Vector2.right*90;View.OnDrag(data);View.OnPointerClick(Pointer(point));
        Assert.That(Board.anchoredPosition,Is.EqualTo(after));Assert.That(Model.RemainingCount,Is.EqualTo(count));
        Contacts();Assert.That(View.transform.Find("Safe Area/Layers/HUD").GetComponent<CanvasGroup>().interactable,Is.False);
        Contacts();View.OnPointerClick(Pointer(PickablePoint()));Assert.That(Model.RemainingCount,Is.EqualTo(count-1));
        yield return new WaitForSecondsRealtime(.7f);
    }
    [UnityTest]public IEnumerator HudTouchesNeverZoomOrInvokeSettingsAndModalKeepsItsGate()
    {
        yield return Load(1);var focus=Focus;var gear=View.transform.Find("Safe Area/Layers/HUD/Level Settings");var p=RectTransformUtility.WorldToScreenPoint(null,gear.position);var scale=Room.localScale;
        Contacts(C(1,focus,TouchPhase.Began));Contacts(C(1,focus),C(2,p,TouchPhase.Began));Contacts(C(1,focus+Vector2.left*120),C(2,p+Vector2.right*120));
        ExecuteEvents.Execute(gear.gameObject,Pointer(p),ExecuteEvents.pointerClickHandler);yield return null;
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.False);Assert.That(Room.localScale,Is.EqualTo(scale));
        Contacts();Contacts();ExecuteEvents.Execute(gear.gameObject,Pointer(p),ExecuteEvents.pointerClickHandler);yield return new WaitForSecondsRealtime(.8f);
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.True);Wheel(focus,8);yield return new WaitForSecondsRealtime(.2f);Assert.That(Room.localScale,Is.EqualTo(scale));
        Contacts();Assert.That(View.transform.Find("Safe Area/Layers/HUD").GetComponent<CanvasGroup>().interactable,Is.False,"Releasing a touch hold must not release a modal gate.");
    }
    [UnityTest]public IEnumerator HudOnePixelJitterKeepsTheInputModuleClickEligible()
    {
        yield return Load(1);var gear=View.transform.Find("Safe Area/Layers/HUD/Level Settings");var p=RectTransformUtility.WorldToScreenPoint(null,gear.position);var data=Pointer(p);
        data.pointerPress=gear.gameObject;data.pointerDrag=View.gameObject;data.position+=Vector2.right;data.delta=Vector2.right;
        ExecuteEvents.ExecuteHierarchy(gear.gameObject,data,ExecuteEvents.initializePotentialDrag);
        typeof(PointerInputModule).GetMethod("ProcessDrag",Private).Invoke(EventSystem.current.currentInputModule,new object[]{data});
        Assert.That(data.eligibleForClick,Is.True,"HUD jitter must retain the module's usual drag threshold.");Assert.That(data.pointerPress,Is.EqualTo(gear.gameObject));
        ExecuteEvents.Execute(gear.gameObject,data,ExecuteEvents.pointerClickHandler);yield return null;Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.True);
    }
    [UnityTest]public IEnumerator DisablingDuringPinchRestoresComposedHudGateAfterAllUp()
    {
        yield return Load(2);var focus=Focus;Contacts(C(1,focus+Vector2.left*40,TouchPhase.Began),C(2,focus+Vector2.right*40,TouchPhase.Began));
        var hud=View.transform.Find("Safe Area/Layers/HUD").GetComponent<CanvasGroup>();Assert.That(hud.interactable,Is.False);
        var view=View;view.enabled=false;yield return null;view.enabled=true;yield return new WaitForSecondsRealtime(.1f);
        Assert.That(hud.interactable&&hud.blocksRaycasts,Is.True,"Re-enable with all physical contacts up must release only the gesture's hold.");
    }
    [UnityTest]public IEnumerator StationaryBoardFingerCrossingAModalMustLiftBeforeAnotherPinch()
    {
        yield return Load(2);var f=Focus;var scale=Room.localScale;
        Contacts(C(1,f+Vector2.left*40,TouchPhase.Began));ClutterHuntApp.Interface.SendCommand(new SetSettingsOpenCommand(true));
        Contacts(C(1,f+Vector2.left*40,TouchPhase.Stationary));ClutterHuntApp.Interface.SendCommand(new SetSettingsOpenCommand(false));
        Contacts(C(1,f+Vector2.left*40),C(2,f+Vector2.right*40,TouchPhase.Began));
        Contacts(C(1,f+Vector2.left*80),C(2,f+Vector2.right*80));yield return new WaitForSecondsRealtime(.25f);
        Assert.That(Room.localScale,Is.EqualTo(scale),"An old stationary board contact must not regain eligibility after a modal.");
        Contacts();Contacts();Contacts(C(3,f+Vector2.left*40,TouchPhase.Began),C(4,f+Vector2.right*40,TouchPhase.Began));
        Contacts(C(3,f+Vector2.left*60),C(4,f+Vector2.right*60));yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Room.localScale.x,Is.GreaterThan(scale.x));
    }
    [UnityTest]public IEnumerator OpeningModalOrSuspendingImmediatelyStopsWheelInterpolation()
    {
        yield return Load(2);var focus=Focus;Wheel(focus,6);yield return null;var scale=Room.localScale;
        ClutterHuntApp.Interface.SendCommand(new SetSettingsOpenCommand(true));yield return new WaitForSecondsRealtime(.2f);Assert.That(Room.localScale,Is.EqualTo(scale),"Wheel zoom must stop when a modal gate appears.");
        ClutterHuntApp.Interface.SendCommand(new SetSettingsOpenCommand(false));Wheel(focus,6);yield return null;scale=Room.localScale;
        View.SendMessage("OnApplicationPause",true);View.SendMessage("OnApplicationPause",false);yield return new WaitForSecondsRealtime(.2f);
        Assert.That(Room.localScale,Is.EqualTo(scale),"A pause/resume without Update between callbacks must still cancel interpolation.");
    }
    [UnityTest]public IEnumerator TenPixelDragLatchSuppressesClickAfterReturningButSmallMotionStillClicks()
    {
        yield return Load(2);var point=PickablePoint();var data=Pointer(point);data.dragging=true;var start=Board.anchoredPosition;var count=Model.RemainingCount;
        View.OnBeginDrag(data);data.position+=new Vector2(5,3);View.OnDrag(data);Assert.That(Board.anchoredPosition,Is.EqualTo(start));View.OnPointerClick(data);View.OnEndDrag(data);
        Assert.That(Model.RemainingCount,Is.EqualTo(count-1),"A sub10px pointer movement remains a click.");yield return new WaitForSecondsRealtime(.8f);
        point=PickablePoint();data=Pointer(point);data.dragging=true;count=Model.RemainingCount;View.OnBeginDrag(data);data.position+=Vector2.right*80;View.OnDrag(data);Assert.That(Board.anchoredPosition.x,Is.GreaterThan(start.x),Diagnostic(point)+" drag="+typeof(FirstLevelView).GetField("dragPointer",Private).GetValue(View));
        data.position=point;View.OnDrag(data);View.OnEndDrag(data);View.OnPointerClick(data);Assert.That(Model.RemainingCount,Is.EqualTo(count),"A drag cannot turn into a click by returning to its origin.");
        yield return Load(1);data=Pointer(Focus);var first=Board.anchoredPosition;View.OnBeginDrag(data);data.position+=Vector2.right*90;View.OnDrag(data);View.OnEndDrag(data);Assert.That(Board.anchoredPosition,Is.EqualTo(first),"No new first-level single pan.");
    }
}
#endif
