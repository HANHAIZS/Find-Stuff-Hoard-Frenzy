#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class MapPagePlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){var scene=SceneManager.GetActiveScene();SceneManager.SetActiveScene(SceneManager.CreateScene("MapCleanup"));if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static Transform Page=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform.Find("Content/Layers/Pages/SafeArea/PageContent/LevelsContent");
    private static Transform Card(int i)=>Page.Find("MapScroll/Viewport/Content/Map"+i.ToString("00"));
    private static IEnumerator Load(){yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;ClutterHuntApp.Interface.SendCommand(new SelectMenuTabCommand(MenuTab.Levels));yield return new WaitForSecondsRealtime(.3f);}
    [UnityTest]public IEnumerator MapReplacesSelectionAndProgressUsesTwentyLevelGroups()
    {
        yield return Load();Assert.That(Page.Find("TitlePlate/Title").GetComponent<Text>().text,Is.EqualTo("Map"));
        var scroll=Page.Find("MapScroll");Assert.That(scroll,Is.Not.Null,"Replace level selection with a vertically scrollable map stack.");
        Assert.That(Page.GetComponentsInChildren<Button>(true),Is.Empty);Assert.That(scroll.GetComponent<ScrollRect>().horizontal,Is.False);
        Assert.That(scroll.Find("Viewport/Content").childCount,Is.EqualTo(6));
        var progress=ClutterHuntApp.Interface.GetModel<ProgressModel>();
        foreach(var count in new[]{0,7,19,20,21,40,120})
        {
            progress.CompletedThrough.Value=count;yield return null;
            for(var i=0;i<6;i++)
            {
                var card=Card(i+1);var completed=Mathf.Clamp(count-i*20,0,20);var unlocked=count>=i*20;
                Assert.That(card.Find("Progress").gameObject.activeSelf,Is.EqualTo(unlocked));
                Assert.That(card.Find("Progress/Count").GetComponent<Text>().text,Is.EqualTo(completed+"/20"));
                Assert.That(card.Find("Progress/Fill").GetComponent<Image>().fillAmount,Is.EqualTo(completed/20f).Within(.0001f));
                Assert.That(card.Find("Frame").GetComponent<Image>().sprite.name,Is.EqualTo(unlocked?"FrameActive":"FrameLocked"));
            }
            Assert.That(Card(1).Find("Window/Artwork").GetComponent<Image>().sprite.name,Is.EqualTo(count>=20?"HouseClean":"HouseMessy"));
            if(count==20)
            {
                Page.Find("MapScroll").GetComponent<ScrollRect>().verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();yield return null;
                System.IO.Directory.CreateDirectory("/private/tmp/map-page/captures");var path="/private/tmp/map-page/captures/Map-completed.png";
                ScreenCapture.CaptureScreenshot(path);for(var f=0;f<120&&!System.IO.File.Exists(path);f++)yield return null;
                Assert.That(System.IO.File.Exists(path),Is.True);
            }
        }
    }
    [UnityTest]public IEnumerator PointerDragScrollsAndProgressWithinGroupPreservesPositionWhileNewGroupRefocuses()
    {
        yield return Load();var scroll=Page.Find("MapScroll").GetComponent<ScrollRect>();Canvas.ForceUpdateCanvases();
        var p=RectTransformUtility.WorldToScreenPoint(null,scroll.viewport.TransformPoint(scroll.viewport.rect.center));
        var data=new PointerEventData(EventSystem.current){position=p,pressPosition=p,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
        var drag=ExecuteEvents.GetEventHandler<IBeginDragHandler>(hits[0].gameObject);Assert.That(drag,Is.EqualTo(scroll.gameObject));
        data.pointerPressRaycast=hits[0];var before=scroll.content.anchoredPosition.y;
        ExecuteEvents.Execute(drag,data,ExecuteEvents.initializePotentialDrag);ExecuteEvents.Execute(drag,data,ExecuteEvents.beginDragHandler);
        data.position=p+Vector2.down*180;data.delta=Vector2.down*180;ExecuteEvents.Execute(drag,data,ExecuteEvents.dragHandler);ExecuteEvents.Execute(drag,data,ExecuteEvents.endDragHandler);
        Assert.That(scroll.content.anchoredPosition.y,Is.LessThan(before-100));scroll.StopMovement();var held=scroll.content.anchoredPosition;
        var progress=ClutterHuntApp.Interface.GetModel<ProgressModel>();progress.CompletedThrough.Value=7;yield return null;
        Assert.That(scroll.content.anchoredPosition,Is.EqualTo(held));progress.CompletedThrough.Value=20;yield return null;
        Assert.That(scroll.verticalNormalizedPosition,Is.GreaterThan(.1f));
        var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();menu.Loading.Value=true;hits.Clear();EventSystem.current.RaycastAll(data,hits);
        Assert.That(hits.Count==0||ExecuteEvents.GetEventHandler<IBeginDragHandler>(hits[0].gameObject)!=scroll.gameObject,Is.True,"Loading must prevent Map drag routing.");menu.Loading.Value=false;
        Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));
    }
    [UnityTest]public IEnumerator ScrollFocusAndReopenKeepInstancesAndNeverEnterGameplay()
    {
        yield return Load();var scroll=Page.Find("MapScroll").GetComponent<ScrollRect>();var id=Card(1).GetInstanceID();
        Assert.That(scroll.verticalNormalizedPosition,Is.EqualTo(0).Within(.01f));scroll.verticalNormalizedPosition=1;yield return null;
        Assert.That(scroll.content.anchoredPosition.y,Is.LessThan(2));
        ClutterHuntApp.Interface.SendCommand(new SelectMenuTabCommand(MenuTab.Home));ClutterHuntApp.Interface.SendCommand(new SelectMenuTabCommand(MenuTab.Levels));yield return null;
        Assert.That(scroll.verticalNormalizedPosition,Is.EqualTo(0).Within(.01f));Assert.That(Card(1).GetInstanceID(),Is.EqualTo(id));
        Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));
    }
}
#endif
