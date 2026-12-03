#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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

public sealed class LevelBoardLiftPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown] public IEnumerator Cleanup(){var active=SceneManager.GetActiveScene();var clean=SceneManager.CreateScene("BoardLiftCleanup");SceneManager.SetActiveScene(clean);if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static RectTransform Board(FirstLevelView v)=>(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(v);
    private static object Layout(FirstLevelView v)=>typeof(FirstLevelView).GetField("portraitScale",Private).GetValue(v);
    private static void CheckBackground(FirstLevelView v)
    {
        var board=Board(v);var background=v.transform.Find("Study Background").GetComponent<RawImage>();
        var sample=new Vector2(30,-250);var point=(Vector2)background.rectTransform.InverseTransformPoint(board.TransformPoint(sample));
        var t=Rect.PointToNormalized(background.rectTransform.rect,point);var uv=background.uvRect.min+Vector2.Scale(background.uvRect.size,t);
        var expected=new Vector2(.5f+sample.x/background.texture.width,.5f+sample.y/background.texture.height);
        Assert.That(Vector2.Distance(uv,expected),Is.LessThan(.0001f),"Background artwork and item coordinates must move together.");
    }
    [UnityTest] public IEnumerator OtherLevelsKeepTheirExtraLiftWhileBottomHudAdapts()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var viewports=new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)};
        for(var n=0;n<viewports.Length;n++)
        {
            var vp=viewports[n];var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),vp.x,vp.y,"Board lift verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                for(var level=1;level<=7;level++)
                {
                    yield return GameplayTestSupport.LoadLevel(level+3);yield return new WaitForSecondsRealtime(1.2f);Canvas.ForceUpdateCanvases();
                    var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var board=Board(view);var room=(RectTransform)board.parent;
                    var layout=Layout(view);var type=layout.GetType();
                    type.GetField("lastPixels",Private).SetValue(layout,Rect.zero);type.GetMethod("Refresh",Private).Invoke(layout,null);
                    var originalLift=room.anchoredPosition.y;
                    var additional=type.GetField("additionalRoomLift",Private);var invalidation=type.GetField("lastPixels",Private);var refresh=type.GetMethod("Refresh",Private);
                    additional.SetValue(layout,0f);invalidation.SetValue(layout,Rect.zero);refresh.Invoke(layout,null);
                    var extra=originalLift-room.anchoredPosition.y;
                    if(level==1)Assert.That(extra,Is.EqualTo(0f).Within(.15f),"Level1 has no extra lift.");
                    else Assert.That(extra,Is.InRange(.01f,120.15f),"Other levels lift within the live playable band, up to120units.");
                    additional.SetValue(layout,level==1?0f:120f);invalidation.SetValue(layout,Rect.zero);refresh.Invoke(layout,null);
                    var hud=(RectTransform)view.transform.Find("Safe Area/Layers/HUD");var tray=(RectTransform)hud.Find("Stash Tray");var tool=(RectTransform)hud.Find("Tool Navigation/Tool 1");
                    var trayBottom=hud.InverseTransformPoint(tray.TransformPoint(new Vector2(0,tray.rect.yMin))).y;
                    var toolTop=hud.InverseTransformPoint(tool.TransformPoint(new Vector2(0,tool.rect.yMax))).y;
                    Assert.That(trayBottom,Is.GreaterThan(toolTop),"The adaptive tray clears the live control row.");
                    CheckBackground(view);layout.GetType().GetMethod("PanTo",Private).Invoke(layout,new object[]{100f});CheckBackground(view);
                    Assert.That(room.anchoredPosition.y,Is.EqualTo(originalLift).Within(.15f),"Drag must not accumulate vertical lift.");
                    layout.GetType().GetMethod("PanTo",Private).Invoke(layout,new object[]{0f});
                    System.IO.Directory.CreateDirectory("/private/tmp/non-first-level-lift/captures");var file="/private/tmp/non-first-level-lift/captures/Level"+level.ToString("00")+"-"+vp.x+"x"+vp.y+"-"+Guid.NewGuid().ToString("N")+".png";
                    ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                }
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
    [UnityTest] public IEnumerator LiftedItemsStillReceivePointerPickupsAndPanWithTheBackground()
    {
        foreach(var level in new[]{2,7})
        {
            yield return GameplayTestSupport.LoadLevel(level+3);for(var i=0;i<10;i++)yield return null;
            var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var board=Board(view);var app=ClutterHuntApp.Interface;var model=app.GetModel<LevelModel>();
            var system=app.GetSystem<LevelSystem>();var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(system);
            var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(model,null);var canUse=typeof(FirstLevelView).GetMethod("CanUseBoard",Private);
            Vector2 point=Vector2.zero;var chosen=-1;
            for(var i=model.Definition.placements.Length-1;i>=0;i--)
            {
                var domain=model.Definition.placements[i].position;var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(domain));
                if(!(bool)canUse.Invoke(view,new object[]{screen,null}))continue;
                if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{domain,remaining})!=i)continue;
                if((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{i,remaining}))continue;
                point=screen;chosen=i;break;
            }
            Assert.That(chosen,Is.GreaterThanOrEqualTo(0),"A visible uncovered item must remain available in the lifted board.");
            var count=model.RemainingCount;var data=new PointerEventData(EventSystem.current){position=point,pressPosition=point,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
            Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(view.gameObject));
            Assert.That(model.RemainingCount,Is.EqualTo(count-1));Assert.That(model.HasItem(chosen),Is.False);
            yield return new WaitForSecondsRealtime(.95f);var start=board.anchoredPosition.x;
            view.OnBeginDrag(data);data.position+=Vector2.right*80;view.OnDrag(data);view.OnEndDrag(data);
            Assert.That(board.anchoredPosition.x,Is.GreaterThan(start));Assert.That(model.RemainingCount,Is.EqualTo(count-1));CheckBackground(view);
        }
    }
}
#endif
