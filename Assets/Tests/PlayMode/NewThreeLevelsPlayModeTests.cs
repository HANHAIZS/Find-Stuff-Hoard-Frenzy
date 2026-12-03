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

public sealed class NewThreeLevelsPlayModeTests
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model=>ClutterHuntApp.Interface.GetModel<LevelModel>();
    private static T Field<T>(string name)=>(T)typeof(FirstLevelView).GetField(name,Private).GetValue(View);
    [SetUp] public void Setup()
    {previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown] public IEnumerator Cleanup()
    {Time.timeScale=1;yield return SceneManager.LoadSceneAsync("MainMenu");FirstLevelView.EditorPreviewLevel=1;AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static Rect ScreenBounds(RectTransform rect)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        var points=corners.Select(p=>RectTransformUtility.WorldToScreenPoint(null,p)).ToArray();
        return Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));
    }
    [UnityTest] public IEnumerator FullScreenArtworkClearsHudAndPreservesIndependentBackgroundAtBothPortraitRatios()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var property=gameType.GetProperty("selectedSizeIndex");var original=(int)property.GetValue(window,null);
        var directory="/private/tmp/new-three-level-runtime";System.IO.Directory.CreateDirectory(directory);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"New three levels verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                property.SetValue(window,index,null);window.Show();window.Focus();window.Repaint();
                for(var level=1;level<=3;level++)
                {
                    yield return GameplayTestSupport.LoadLevel(level,true);yield return new WaitForSecondsRealtime(1.2f);Canvas.ForceUpdateCanvases();
                    Assert.That(Screen.width,Is.EqualTo(viewport.x));Assert.That(Screen.height,Is.EqualTo(viewport.y));
                    var fullBackground=View.transform.Find("Study Background").GetComponent<RawImage>();
                    Assert.That(fullBackground.texture.width,Is.EqualTo(1254),"Full-screen background must use source art, with no black surround.");
                    var board=Field<RectTransform>("board");var room=(RectTransform)board.parent;var images=Field<Image[]>("boardItems");
                    var hud=View.transform.Find("Safe Area/Layers/HUD");var tray=(RectTransform)hud.Find("Stash Tray");
                    var diagnostics=string.Join("\n",new[]{"canvas="+View.GetComponent<Canvas>().pixelRect,"safe="+UnityEngine.Device.Screen.safeArea,"layer="+hud.parent.localPosition+" scale="+hud.parent.localScale+" rect="+((RectTransform)hud.parent).rect,"hud="+hud.localPosition+" scale="+hud.localScale+" rect="+((RectTransform)hud).rect,"safeRoot="+hud.parent.parent.localPosition+" rect="+((RectTransform)hud.parent.parent).rect,"order="+ScreenBounds((RectTransform)hud.Find("Order 1"))});
                    System.IO.File.WriteAllText(directory+"/layout.txt",diagnostics);
                    foreach(var order in Enumerable.Range(1,3).Select(i=>(RectTransform)hud.Find("Order "+i)))
                    { var rect=ScreenBounds(order); Assert.That(rect.yMax,Is.LessThanOrEqualTo(Screen.height),"Order must be visible. "+diagnostics);Assert.That(rect.yMin,Is.GreaterThan(0)); }
                    var bottom=ScreenBounds(tray).yMax;var top=Enumerable.Range(1,3).Select(i=>ScreenBounds((RectTransform)hud.Find("Order "+i+"/Count Badge")).yMin).Min();
                    for(var item=0;item<images.Length;item++)
                    {
                        var placement=Model.Definition.placements[item];var shape=Model.Definition.shapes[placement.shape];
                        Assert.That(images[item].rectTransform.rect.size,Is.EqualTo(shape.displaySize),"Rendered display canvas: "+level+"/"+item);
                        Assert.That((Vector2)images[item].rectTransform.localScale,Is.EqualTo(placement.scale));
                        foreach(var vertex in shape.outline)
                        {
                            var point=placement.position+(Vector2)(Quaternion.Euler(0,0,placement.angle)*Vector2.Scale(vertex,placement.scale));
                            var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(point));
                            var layout=Field<Component>("portraitScale");var limit=(float)layout.GetType().GetField("panLimit",Private).GetValue(layout);
                            var travel=limit*room.lossyScale.x;
                            Assert.That(screen.x+travel,Is.GreaterThanOrEqualTo(0),"Left item unreachable by pan: "+item);
                            Assert.That(screen.x-travel,Is.LessThanOrEqualTo(Screen.width),"Right item unreachable by pan: "+item);
                            Assert.That(screen.y,Is.InRange(bottom+1,top-1),"Initial HUD overlap: "+level+"/"+item);
                        }
                    }
                    var background=fullBackground;
                    Assert.That(background.rectTransform.rect.size,Is.EqualTo(((RectTransform)board.parent.parent).rect.size));
                    var center=background.rectTransform.rect.center+new Vector2(16,-20);
                    var local=(Vector2)board.InverseTransformPoint(background.rectTransform.TransformPoint(center));
                    var normalized=Rect.PointToNormalized(background.rectTransform.rect,center);
                    var actual=background.uvRect.min+Vector2.Scale(background.uvRect.size,normalized);
                    var expected=Vector2.one*.5f+local/(1254f*(level==3?1.15f:1f));
                    Assert.That(Vector2.Distance(actual,expected),Is.LessThan(.0001f),"Background magnification must stay independent.");
                    Assert.That(Model.TimeLimitSeconds,Is.EqualTo(level==1?180:240));
                    Assert.That(View.transform.Find("Safe Area/Layers/Guides/First Level Tutorial"),Is.Null);
                    var guide=View.transform.Find("Safe Area/Layers/Guides/Zoom Tutorial");Assert.That(guide!=null,Is.EqualTo(level==2));
                    var path=directory+"/Level"+level+"-"+viewport.x+"x"+viewport.y+".png";
                    if(System.IO.File.Exists(path))System.IO.File.Delete(path);
                    ScreenCapture.CaptureScreenshot(path);yield return new WaitForEndOfFrame();
                    for(var frame=0;frame<120&&!System.IO.File.Exists(path);frame++)yield return null;
                    Assert.That(System.IO.File.Exists(path),Is.True);
                }
            }
            finally{property.SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
    [UnityTest] public IEnumerator BackgroundMagnificationNeverChangesItemWorldPose()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(1.2f);
        var board=Field<RectTransform>("board");var room=(RectTransform)board.parent;var scale=room.localScale;var position=room.anchoredPosition;
        var item=Field<Image[]>("boardItems")[0].rectTransform;var corners=new Vector3[4];item.GetWorldCorners(corners);
        var layout=Field<Component>("portraitScale");var type=layout.GetType();
        type.GetField("artworkBackgroundScale",Private).SetValue(layout,1.15f);
        type.GetField("lastPixels",Private).SetValue(layout,Rect.zero);type.GetMethod("Refresh",Private).Invoke(layout,null);
        Assert.That(room.localScale,Is.EqualTo(scale));Assert.That(room.anchoredPosition,Is.EqualTo(position));
        var after=new Vector3[4];item.GetWorldCorners(after);Assert.That(after,Is.EqualTo(corners));
    }
    [UnityTest] public IEnumerator ZoomAndRealPointerDragReachBothEndsWithBackgroundStillAligned()
    {
        for(var level=1;level<=3;level++)
        {
            yield return GameplayTestSupport.LoadLevel(level);yield return new WaitForSecondsRealtime(1.2f);
            var board=Field<RectTransform>("board");var room=(RectTransform)board.parent;var layout=Field<Component>("portraitScale");var type=layout.GetType();
            var background=View.transform.Find("Study Background").GetComponent<RawImage>();
            var focus=new Vector2(Screen.width*.5f,Screen.height*.5f);
            type.GetMethod("ZoomAt",Private).Invoke(layout,new object[]{focus,1.6f,null});yield return new WaitForSecondsRealtime(.7f);
            Assert.That((float)type.GetProperty("ZoomFactor",Private).GetValue(layout),Is.EqualTo(1.6f).Within(.005f));
            foreach(var direction in new[]{-1f,1f})
            {
                var pointer=new PointerEventData(EventSystem.current){pointerId=-1,position=focus,pressPosition=focus,button=PointerEventData.InputButton.Left};
                View.OnBeginDrag(pointer);pointer.position+=Vector2.right*direction*100000f;View.OnDrag(pointer);View.OnEndDrag(pointer);
                var limit=(float)type.GetField("panLimit",Private).GetValue(layout);
                Assert.That(board.anchoredPosition.x,Is.EqualTo(direction*limit).Within(.001f),"Real drag did not reach pan boundary.");
                var center=background.rectTransform.rect.center;
                var local=(Vector2)board.InverseTransformPoint(background.rectTransform.TransformPoint(center));
                var actual=background.uvRect.center;var expected=Vector2.one*.5f+local/(1254f*(level==3?1.15f:1f));
                Assert.That(Vector2.Distance(actual,expected),Is.LessThan(.0001f),"UV drift at pan boundary after zoom.");
            }
        }
    }
    [UnityTest] public IEnumerator NewThreeUseSameRealWheelPinchLimitsFocusAndReplayAsLegacyRoom()
    {
        foreach(var level in new[]{1,2,3,10})
        {
            yield return GameplayTestSupport.LoadLevel(level);yield return new WaitForSecondsRealtime(1.2f);
            var board=Field<RectTransform>("board");var room=(RectTransform)board.parent;var initial=room.localScale;
            var hud=(RectTransform)View.transform.Find("Safe Area/Layers/HUD");var hudPosition=hud.position;var hudScale=hud.lossyScale;
            var focus=new Vector2(Screen.width*.5f,Screen.height*.5f);var count=Model.RemainingCount;
            var layout=Field<Component>("portraitScale");var type=layout.GetType();var contacts=typeof(FirstLevelView).GetMethod("ProcessViewportContacts",Private);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board,focus,null,out var anchor);
            View.OnScroll(new PointerEventData(EventSystem.current){position=focus,scrollDelta=new Vector2(0,1000)});
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That((float)type.GetProperty("ZoomFactor",Private).GetValue(layout),Is.EqualTo(2f).Within(.005f),"Wheel max: level "+level);
            Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(anchor)),focus),Is.LessThan(2f));
            View.OnScroll(new PointerEventData(EventSystem.current){position=focus,scrollDelta=new Vector2(0,-1000)});
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That((float)type.GetProperty("ZoomFactor",Private).GetValue(layout),Is.EqualTo(1f).Within(.005f),"Wheel min: level "+level);
            contacts.Invoke(View,new object[]{new[]{new ViewportContact(1,focus+Vector2.left*40,TouchPhase.Began),new ViewportContact(2,focus+Vector2.right*40,TouchPhase.Began)}});
            contacts.Invoke(View,new object[]{new[]{new ViewportContact(1,focus+Vector2.left*100,TouchPhase.Moved),new ViewportContact(2,focus+Vector2.right*100,TouchPhase.Moved)}});
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That((float)type.GetProperty("ZoomFactor",Private).GetValue(layout),Is.EqualTo(2f).Within(.005f),"Actual pinch max: level "+level);
            contacts.Invoke(View,new object[]{new ViewportContact[0]});contacts.Invoke(View,new object[]{new ViewportContact[0]});
            Assert.That(hud.position,Is.EqualTo(hudPosition));Assert.That(hud.lossyScale,Is.EqualTo(hudScale));Assert.That(Model.RemainingCount,Is.EqualTo(count));
            typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(View,null);yield return null;
            Assert.That((float)type.GetProperty("ZoomFactor",Private).GetValue(layout),Is.EqualTo(1f));Assert.That(room.localScale,Is.EqualTo(initial));
        }
    }
    [UnityTest] public IEnumerator ShiftedCourtyardAndSecondRoomKeepBudgetAndLoseOldTutorials()
    {
        foreach(var level in new[]{4,5})
        {
            yield return GameplayTestSupport.LoadLevel(level,true);yield return null;
            Assert.That(Model.TimeLimitSeconds,Is.EqualTo(900));
            Assert.That(Model.RemainingCount,Is.EqualTo(level==4?24:80));
            Assert.That(View.transform.Find("Safe Area/Layers/Guides/First Level Tutorial"),Is.Null);
            Assert.That(View.transform.Find("Safe Area/Layers/Guides/Zoom Tutorial"),Is.Null);
            Assert.That(Field<RectTransform>("board").Cast<Transform>().Count(t=>t.name.StartsWith("Contact Shadow ")),Is.EqualTo(level==4?24:0));
        }
    }
    [Serializable] private sealed class SolveRoute { public int[] route; }
    [UnityTest] public IEnumerator LevelOneCanWinWithoutRevival()=>ReplayNoRevive(1);
    [UnityTest] public IEnumerator LevelTwoCanWinWithoutRevival()=>ReplayNoRevive(2);
    [UnityTest] public IEnumerator LevelThreeCanWinWithoutRevival()=>ReplayNoRevive(3);
    private static IEnumerator ReplayNoRevive(int number)
    {
        var route=JsonUtility.FromJson<SolveRoute>(System.IO.File.ReadAllText("Docs/Features/Evidence/new-three-levels/no-revive-route"+number.ToString("00")+".json")).route;
        yield return GameplayTestSupport.LoadLevel(number);yield return new WaitForSecondsRealtime(1.2f);
        var board=Field<RectTransform>("board");var layout=Field<Component>("portraitScale");
        var system=ClutterHuntApp.Interface.GetSystem<LevelSystem>();var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(system);
        var type=geometry.GetType();var bounds=(Rect[])type.GetField("bounds",Private).GetValue(geometry);
        var startCoins=ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value;var peak=0;
        foreach(var item in route)
        {
            Assert.That(Model.Status,Is.EqualTo(LevelStatus.Playing),"Round failed before item "+item);
            Assert.That(Model.HasItem(item),Is.True);var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(Model,null);
            Assert.That((bool)type.GetMethod("IsCovered").Invoke(geometry,new[]{(object)item,remaining}),Is.False,"Solver coverage mismatch "+item);
            layout.GetType().GetMethod("PanTo",Private).Invoke(layout,new object[]{-bounds[item].center.x});
            var clicked=false;
            for(var y=1;y<16&&!clicked;y++)for(var x=1;x<16&&!clicked;x++)
            {
                var local=bounds[item].min+Vector2.Scale(bounds[item].size,new Vector2(x/16f,y/16f));
                if((int)type.GetMethod("Hit").Invoke(geometry,new[]{(object)local,remaining})!=item)continue;
                var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(local));
                if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(View,new object[]{screen,null}))continue;
                var data=new PointerEventData(EventSystem.current){pointerId=-1,position=screen,pressPosition=screen,button=PointerEventData.InputButton.Left};
                var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                if(hits.Count==0||ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=View.gameObject)continue;
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
                Assert.That(Model.HasItem(item),Is.False,"Pointer failed at item "+item);clicked=true;
            }
            Assert.That(clicked,Is.True,"No reachable pointer target for item "+item);
            peak=Mathf.Max(peak,Model.Stash.Count);Assert.That(Model.Status,Is.Not.EqualTo(LevelStatus.Failed));
            var deadline=Time.realtimeSinceStartup+8;
            while(Field<bool>("busy")&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(Field<bool>("busy"),Is.False);yield return null;
        }
        Assert.That(Model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(Model.RemainingCount,Is.Zero);Assert.That(Model.Stash,Is.Empty);
        Assert.That(Model.TimeExpired,Is.False);Assert.That(Model.ElapsedSeconds,Is.LessThan(Model.TimeLimitSeconds));
        Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value,Is.EqualTo(startCoins),"No revival, tool or time-extension spend permitted.");
        System.IO.Directory.CreateDirectory("/private/tmp/three-level-solve");
        System.IO.File.WriteAllText("/private/tmp/three-level-solve/runtime"+number+".json","{\"level\":"+number+",\"won\":true,\"clicks\":"+route.Length+",\"peakStash\":"+peak+",\"elapsedSeconds\":"+Model.ElapsedSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"budgetSeconds\":"+Model.TimeLimitSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"revivals\":0,\"tools\":0,\"timeExtensions\":0}");
    }
    private static void RaycastPickup(string stage,int pointerId)
    {
        var board=Field<RectTransform>("board");var system=ClutterHuntApp.Interface.GetSystem<LevelSystem>();
        var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(system);var type=geometry.GetType();
        var bounds=(Rect[])type.GetField("bounds",Private).GetValue(geometry);
        var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(Model,null);
        var items=Enumerable.Range(0,bounds.Length).Where(i=>Model.HasItem(i)).OrderByDescending(i=>Enumerable.Range(0,Model.OrderSlotCount).Any(slot=>Model.OrderAt(slot)?.category==Model.Definition.shapes[Model.Definition.placements[i].shape].category));
        foreach(var item in items)
        {
            if((bool)type.GetMethod("IsCovered").Invoke(geometry,new[]{(object)item,remaining}))continue;
            for(var y=1;y<10;y++)for(var x=1;x<10;x++)
            {
                var point=bounds[item].min+Vector2.Scale(bounds[item].size,new Vector2(x/10f,y/10f));
                if((int)type.GetMethod("Hit").Invoke(geometry,new[]{(object)point,remaining})!=item)continue;
                var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(point));
                if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(View,new object[]{screen,null}))continue;
                var data=new PointerEventData(EventSystem.current){pointerId=pointerId,position=screen,pressPosition=screen,button=PointerEventData.InputButton.Left};
                var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                Assert.That(hits,Is.Not.Empty,stage);
                Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),Is.EqualTo(View.gameObject),stage+" intercepted by "+hits[0].gameObject.name);
                var count=Model.RemainingCount;
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
                Assert.That(Model.HasItem(item),Is.False,stage+" click ignored; item="+item+" hudBlocked="+Field<bool>("viewportHudBlocked")+" drag="+Field<bool>("dragExceededThreshold"));
                Assert.That(Model.RemainingCount,Is.EqualTo(count-1));return;
            }
        }
        Assert.Fail("No visible uncovered test target: "+stage);
    }
    [UnityTest] public IEnumerator NewThreeClicksPassThroughEventSystemBeforeAndAfterWheelDragAndPinch()
    {
        for(var level=1;level<=3;level++)
        {
            yield return GameplayTestSupport.LoadLevel(level,true);yield return new WaitForSecondsRealtime(1.2f);
            var focus=new Vector2(Screen.width*.5f,Screen.height*.5f);
            for(var stage=0;stage<5;stage++)
            {
                if(stage==1)
                {View.OnScroll(new PointerEventData(EventSystem.current){position=focus,scrollDelta=new Vector2(0,4)});yield return new WaitForSecondsRealtime(.65f);}
                if(stage==2||stage==3)
                {
                    var drag=new PointerEventData(EventSystem.current){pointerId=-1,position=focus,pressPosition=focus,button=PointerEventData.InputButton.Left};
                    View.OnBeginDrag(drag);drag.position+=Vector2.right*(stage==2?120:-240);View.OnDrag(drag);View.OnEndDrag(drag);yield return null;
                }
                if(stage==4)
                {
                    var contacts=typeof(FirstLevelView).GetMethod("ProcessViewportContacts",Private);
                    contacts.Invoke(View,new object[]{new[]{new ViewportContact(1,focus+Vector2.left*50,TouchPhase.Began),new ViewportContact(2,focus+Vector2.right*50,TouchPhase.Began)}});
                    contacts.Invoke(View,new object[]{new[]{new ViewportContact(1,focus+Vector2.left*65),new ViewportContact(2,focus+Vector2.right*65)}});
                    yield return new WaitForSecondsRealtime(.65f);
                    contacts.Invoke(View,new object[]{new ViewportContact[0]});contacts.Invoke(View,new object[]{new ViewportContact[0]});yield return null;
                }
                RaycastPickup("level="+level+" stage="+stage,stage==4?3:-1);
                var deadline=Time.realtimeSinceStartup+5;
                while(Field<bool>("busy")&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(Field<bool>("busy"),Is.False);yield return null;
            }
        }
    }
    [UnityTest] public IEnumerator NewLevelsUseExistingPointerOcclusionOrdersAndTemporaryStorage()
    {
        for(var level=1;level<=3;level++)
        {
            yield return GameplayTestSupport.LoadLevel(level);yield return new WaitForSecondsRealtime(.5f);
            foreach(var activeOrder in new[]{true,false})
            {
                var board=Field<RectTransform>("board");var system=ClutterHuntApp.Interface.GetSystem<LevelSystem>();
                var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(system);
                var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);
                var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(Model,null);
                var canUse=typeof(FirstLevelView).GetMethod("CanUseBoard",Private);var count=Model.RemainingCount;var picked=false;
                for(var item=count==0?-1:Model.Definition.placements.Length-1;item>=0&&!picked;item--)
                {
                    if(!Model.HasItem(item))continue;
                    var category=Model.Definition.shapes[Model.Definition.placements[item].shape].category;
                    if(Enumerable.Range(0,Model.OrderSlotCount).Any(s=>Model.OrderAt(s)?.category==category)!=activeOrder)continue;
                    if((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new[]{(object)item,remaining}))continue;
                    for(var y=1;y<10&&!picked;y++)for(var x=1;x<10&&!picked;x++)
                    {
                        var local=bounds[item].min+Vector2.Scale(bounds[item].size,new Vector2(x/10f,y/10f));
                        if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new[]{(object)local,remaining})!=item)continue;
                        var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(local));
                        if(!(bool)canUse.Invoke(View,new object[]{screen,null}))continue;
                        View.OnPointerClick(new PointerEventData(EventSystem.current){position=screen,button=PointerEventData.InputButton.Left});
                        Assert.That(Model.HasItem(item),Is.False,"Real pointer pickup rejected: "+level+"/"+item);picked=true;
                    }
                }
                Assert.That(picked,Is.True,"Need visible item for "+(activeOrder?"order":"stash")+" in level "+level);
                Assert.That(Model.RemainingCount,Is.EqualTo(count-1));
                if(!activeOrder)Assert.That(Model.Stash.Count,Is.EqualTo(1));
                yield return new WaitForSecondsRealtime(1.2f);
            }
        }
    }
}
#endif
