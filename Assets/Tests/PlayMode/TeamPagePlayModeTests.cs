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
public sealed class TeamPagePlayModeTests
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("TeamTestCleanup");SceneManager.SetActiveScene(cleanup);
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
    [UnityTest]public IEnumerator TeamArtFitsAndDecorationPreservesSharedControls()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Team verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
                Click(Control("Navigation/TeamTab"));yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();
                var rank=Control("PageContent/TeamContent");var body=rank.Find("LockedContent");
                Assert.That(body,Is.Not.Null,"Team must have its framed locked preview.");
                var header=Root.Find("Content/Layers/Pages/Background/TeamTopBar");Assert.That(header,Is.Not.Null);Assert.That(header.gameObject.activeSelf,Is.True);
                var titleCorners=new Vector3[4];var walletCorners=new Vector3[4];
                ((RectTransform)rank.Find("TitlePlate")).GetWorldCorners(titleCorners);
                ((RectTransform)Control("WalletHud")).GetWorldCorners(walletCorners);
                Assert.That(titleCorners[1].y,Is.LessThanOrEqualTo(UnityEngine.Device.Screen.safeArea.yMax-8),"Team title must remain below the safe top.");
                Assert.That(rank.Find("TitlePlate/Title").GetComponent<Text>().text,Is.EqualTo("Team"));
                Assert.That(body.Find("UnlockCaption").GetComponent<Text>().text,Is.EqualTo("Unlocks at level 50"));
                Assert.That(body.Find("ArtworkMask/Artwork").GetComponent<Image>().sprite.name,Is.EqualTo("Background"));
                Assert.That(body.Find("ArtworkFrame").GetComponent<Image>().sprite.name,Is.EqualTo("ArtworkFrame"));
                var frame=(RectTransform)body.Find("ArtworkFrame");var corners=new Vector3[4];frame.GetWorldCorners(corners);
                foreach(var corner in corners){var pt=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(pt.x,Is.InRange(1f,Screen.width-1f));Assert.That(pt.y,Is.LessThan(titleCorners[0].y-8));Assert.That(pt.y,Is.GreaterThan(Screen.height*.15f));}
                foreach(var t in rank.GetComponentsInChildren<Text>()){Assert.That(t.font.name,Does.Contain("Mikado"));Assert.That(t.cachedTextGenerator.vertexCount,Is.GreaterThan(0),t.text);}
                foreach(var g in rank.GetComponentsInChildren<Graphic>())Assert.That(g.raycastTarget,Is.False,g.name);
                var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Application.temporaryCachePath;Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"Team-"+viewport.x+"x"+viewport.y+".png");ScreenCapture.CaptureScreenshot(file);for(var f=0;f<20;f++)yield return null;Assert.That(File.Exists(file),Is.True);
                var balance=ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value;
                Assert.That(Control("WalletHud/Coins").gameObject.activeInHierarchy,Is.False);
                Assert.That(Control("WalletHud/Energy").gameObject.activeInHierarchy,Is.False);
                Control("WalletHud/Coins/Add").GetComponent<Button>().onClick.Invoke();
                Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value,Is.EqualTo(balance));
                Assert.That(Control("SettingsButton").gameObject.activeInHierarchy,Is.False,"Settings belongs only to HOME.");
                var id=body.GetInstanceID();
                foreach(var name in new[]{"Shop","Home","Rank","Levels"})
                {
                    Click(Control("Navigation/"+name+"Tab"));yield return new WaitForSecondsRealtime(.25f);
                    Assert.That(header.gameObject.activeSelf,Is.False,name+" must not inherit the Team top bar.");
                    Assert.That(Root.Find("Content/Layers/Pages/Background/RankTopBar").gameObject.activeSelf,Is.EqualTo(name=="Rank"));
                }
                Click(Control("Navigation/TeamTab"));yield return new WaitForSecondsRealtime(.25f);
                Assert.That(header.gameObject.activeSelf,Is.True);Assert.That(rank.Find("LockedContent").GetInstanceID(),Is.EqualTo(id));
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
