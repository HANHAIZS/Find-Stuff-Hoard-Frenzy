#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
public sealed class LevelsHeaderPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("LevelsHeaderTestCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Control(string path)=>Root.Find("Content/Layers/Pages/SafeArea/"+path);
    private static void Click(Transform t)
    {
        Assert.That(t,Is.Not.Null);var r=(RectTransform)t;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Assert.That(hits.Count,Is.GreaterThan(0),t.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    [UnityTest]public IEnumerator MapHeaderAndScrollFitAndSettingsOnlyOpensFromHome()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Levels verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
                var gear=Control("SettingsButton");var model=ClutterHuntApp.Interface.GetModel<MenuModel>();
                Assert.That(gear.gameObject.activeInHierarchy,Is.True);
                foreach(var name in new[]{"Shop","Rank","Team","Levels"})
                {
                    Click(Control("Navigation/"+name+"Tab"));yield return new WaitForSecondsRealtime(.3f);
                    Assert.That(gear.gameObject.activeInHierarchy,Is.False,name+" must hide settings.");
                    gear.GetComponent<Button>().onClick.Invoke();yield return null;
                    Assert.That(model.SettingsOpen.Value,Is.False,"Hidden settings callback must not open a popup.");
                    Assert.That(UnityEngine.Object.FindObjectsOfType<SettingsPopupView>(true),Is.Empty);
                }
                Canvas.ForceUpdateCanvases();var levels=Control("PageContent/LevelsContent");var plate=levels.Find("TitlePlate");
                Assert.That(plate,Is.Not.Null,"Levels needs its rounded title plate.");
                Assert.That(plate.Find("Title").GetComponent<Text>().text,Is.EqualTo("Map"));
                var header=Root.Find("Content/Layers/Pages/Background/LevelsTopBar");Assert.That(header.gameObject.activeSelf,Is.True);
                Assert.That(header.GetComponent<Image>().sprite.name,Is.EqualTo("NavigationBase"));
                Assert.That(plate.GetComponent<Image>().sprite.name,Is.EqualTo("TitlePlate"));
                var pc=new Vector3[4];((RectTransform)plate).GetWorldCorners(pc);var wc=new Vector3[4];((RectTransform)Control("WalletHud")).GetWorldCorners(wc);
                Assert.That(pc[1].y,Is.LessThanOrEqualTo(UnityEngine.Device.Screen.safeArea.yMax-8));
                var home=Control("PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>();
                var nav=new Vector3[4];((RectTransform)Control("Navigation")).GetWorldCorners(nav);
                Assert.That(levels.GetComponentsInChildren<Button>(true),Is.Empty);
                var scroll=levels.Find("MapScroll").GetComponent<ScrollRect>();var sc=new Vector3[4];scroll.viewport.GetWorldCorners(sc);
                Assert.That(sc[1].y,Is.LessThan(pc[0].y-8),"Map content stays below the fixed title.");
                var navPoint=Control("Navigation").TransformPoint(new Vector3(0,168,0));
                Assert.That(sc[0].y,Is.GreaterThan(navPoint.y-20),"Map clipping stops above navigation.");
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(),Is.Not.Null);
                var map=scroll.content.Find("Map01");var title=map.Find("Ribbon/Name").GetComponent<Text>();
                Assert.That(title.font.name,Is.EqualTo("MikadoBlack"));Assert.That(title.text,Is.EqualTo("House and Yard"));
                foreach (Transform card in scroll.content)
                {
                    var caption = card.Find("Ribbon/Name").GetComponent<Text>();
                    Assert.That(caption.GetComponents<Shadow>(),Is.Empty,"Use a single rounded edge instead of diagonal/offset shadows: "+caption.text);
                    Assert.That(caption.GetComponents<IMeshModifier>().Length,Is.EqualTo(2),"One curve followed by one edge.");
                    Assert.That(caption.preferredWidth, Is.LessThanOrEqualTo(caption.rectTransform.rect.width), caption.text);
                    Assert.That(caption.cachedTextGenerator.lineCount, Is.LessThanOrEqualTo(1), caption.text);
                }

                var curve = title.GetComponent<MapRibbonTitleCurve>();
                Assert.That(curve, Is.Not.Null);
                var curvedBounds = title.canvasRenderer.GetMesh().bounds;
                Assert.That(curvedBounds.size.x, Is.InRange(375f, 440f));
                curve.enabled = false;
                Canvas.ForceUpdateCanvases();
                var straightBounds = title.canvasRenderer.GetMesh().bounds;
                Assert.That(curvedBounds.size.y, Is.GreaterThan(straightBounds.size.y + 6f));
                curve.enabled = true;
                Canvas.ForceUpdateCanvases();
                ClutterHuntApp.Interface.GetModel<ProgressModel>().CompletedThrough.Value=17;yield return null;Canvas.ForceUpdateCanvases();
                var countText=map.Find("Progress/Count").GetComponent<Text>();var countMesh=countText.canvasRenderer.GetMesh();
                Assert.That(countMesh.vertexCount,Is.GreaterThan(0),"Mikado progress digits must render actual vertices.");
                foreach(var g in header.GetComponentsInChildren<Graphic>())Assert.That(g.raycastTarget,Is.False);
                var folder="/private/tmp/map-page/captures";Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"Map-"+viewport.x+"x"+viewport.y+".png");ScreenCapture.CaptureScreenshot(file);for(var f=0;f<20;f++)yield return null;Assert.That(File.Exists(file),Is.True);
                Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);
                Assert.That(header.gameObject.activeSelf,Is.False);Assert.That(gear.gameObject.activeInHierarchy,Is.True);
                Click(gear);yield return null;var popup=UnityEngine.Object.FindObjectOfType<SettingsPopupView>();Assert.That(popup,Is.Not.Null);var id=popup.GetInstanceID();
                Click(Control("Navigation/LevelsTab"));Assert.That(model.Selected.Value,Is.EqualTo(MenuTab.Home));
                popup.Close();yield return new WaitForSecondsRealtime(.18f);yield return null;
                Click(Control("Navigation/LevelsTab"));yield return new WaitForSecondsRealtime(.3f);Assert.That(gear.gameObject.activeInHierarchy,Is.False);
                gear.GetComponent<Button>().onClick.Invoke();Assert.That(model.SettingsOpen.Value,Is.False);
                Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);Click(gear);yield return null;
                Assert.That(UnityEngine.Object.FindObjectOfType<SettingsPopupView>().GetInstanceID(),Is.EqualTo(id));
                UnityEngine.Object.FindObjectOfType<SettingsPopupView>().Close();yield return null;
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
