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

public sealed class LevelQuitPopupPlayModeTests
{
    private object previous;
    private Action<ClutterHuntApp> patch;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);
        ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        var scene=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("QuitPopupCleanup");
        SceneManager.SetActiveScene(cleanup);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static void Click(Transform target)
    {
        Assert.That(target,Is.Not.Null);Canvas.ForceUpdateCanvases();var r=(RectTransform)target;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty,target.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(target.gameObject),target.name);
    }
    [UnityTest] public IEnumerator PortraitArtworkFitsAndCancelPreservesPannedRound()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Quit popup verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("Level03");for(var f=0;f<12;f++)yield return null;
                var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var board=(RectTransform)typeof(FirstLevelView).GetField("board",flags).GetValue(view);
                var portrait=typeof(FirstLevelView).GetField("portraitScale",flags).GetValue(view);
                portrait.GetType().GetMethod("PanTo",flags).Invoke(portrait,new object[]{-120f});
                Assert.That(Mathf.Abs(board.anchoredPosition.x),Is.GreaterThan(1f),"Exercise cancellation with a moved camera.");
                var pan=board.anchoredPosition;var app=ClutterHuntApp.Interface;var model=app.GetModel<LevelModel>();
                var definition=model.Definition;var remaining=model.RemainingCount;var energy=app.GetModel<WalletModel>().Energy.Value;
                var layers=view.transform.Find("Safe Area/Layers");Assert.That(view.GetComponentsInChildren<LevelQuitPopupView>(true),Is.Empty);
                Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
                var rail=UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();Click(rail.transform.Find("PopupContent/Exit"));
                for(var f=0;f<5;f++)yield return null;Canvas.ForceUpdateCanvases();
                var quit=UnityEngine.Object.FindObjectOfType<LevelQuitPopupView>();var content=quit.transform.Find("PopupContent");
                Assert.That(layers.Find("Toasts/Hint").gameObject.activeSelf,Is.False,"The old gameplay hint must not cover the quit popup.");
                Assert.That(quit.GetComponentsInChildren<Canvas>(true),Is.Empty);
                Assert.That(content.Find("Inset/Character").GetComponent<Image>().sprite.name,Is.EqualTo("Character"));
                Assert.That(content.Find("Inset/Heart").GetComponent<Image>().sprite.name,Is.EqualTo("Heart"));
                Assert.That(content.Find("Quit/Caption").GetComponent<Text>().text,Is.EqualTo("Quit"));
                foreach(var rect in new[]{(RectTransform)content,(RectTransform)content.Find("TitleBar"),(RectTransform)content.Find("Close"),(RectTransform)content.Find("Quit")})
                {
                    var corners=new Vector3[4];rect.GetWorldCorners(corners);
                    foreach(var corner in corners)
                    {
                        var pt=RectTransformUtility.WorldToScreenPoint(null,corner);
                        Assert.That(pt.x,Is.InRange(0f,(float)viewport.x),rect.name);Assert.That(pt.y,Is.InRange(0f,(float)viewport.y),rect.name);
                    }
                }
                foreach(var label in content.GetComponentsInChildren<Text>())
                {
                    Assert.That(label.font.name,Does.Contain("Mikado"));Assert.That(label.cachedTextGenerator.vertexCount,Is.GreaterThan(0),label.text);
                }
                var dim=(RectTransform)quit.transform.Find("DimBackground");var dimCorners=new Vector3[4];dim.GetWorldCorners(dimCorners);
                var dimMin=RectTransformUtility.WorldToScreenPoint(null,dimCorners[0]);var dimMax=RectTransformUtility.WorldToScreenPoint(null,dimCorners[2]);
                Assert.That(dimMin.x,Is.LessThanOrEqualTo(1));Assert.That(dimMin.y,Is.LessThanOrEqualTo(1));
                Assert.That(dimMax.x,Is.GreaterThanOrEqualTo(viewport.x-1));Assert.That(dimMax.y,Is.GreaterThanOrEqualTo(viewport.y-1));
                var outside=new PointerEventData(EventSystem.current){position=new Vector2(12,12)};var hits=new List<RaycastResult>();
                EventSystem.current.RaycastAll(outside,hits);Assert.That(hits,Is.Not.Empty);Assert.That(hits[0].gameObject,Is.SameAs(dim.gameObject));
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,outside,ExecuteEvents.pointerClickHandler);Assert.That(quit.IsOpen,Is.True);
                System.IO.Directory.CreateDirectory("/private/tmp/clutter-level-quit");
                var file="/private/tmp/clutter-level-quit/Quit-"+viewport.x+"x"+viewport.y+".png";
                ScreenCapture.CaptureScreenshot(file);for(var f=0;f<15;f++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                var id=quit.GetInstanceID();Click(content.Find("Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
                Assert.That(model.Definition,Is.SameAs(definition));Assert.That(model.RemainingCount,Is.EqualTo(remaining));
                Assert.That(board.anchoredPosition,Is.EqualTo(pan));Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(energy));
                Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts,Is.True);
                Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);Click(rail.transform.Find("PopupContent/Exit"));yield return null;
                Assert.That(UnityEngine.Object.FindObjectOfType<LevelQuitPopupView>().GetInstanceID(),Is.EqualTo(id));
                view.enabled=false;yield return null;Assert.That(app.GetModel<MenuModel>().LevelQuitOpen.Value,Is.False);
                Assert.That(app.GetUtility<GameFoundation.UI.UiPopupRouter>().ActiveView,Is.Null);
            }
            finally
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});
            }
        }
    }
}
#endif
