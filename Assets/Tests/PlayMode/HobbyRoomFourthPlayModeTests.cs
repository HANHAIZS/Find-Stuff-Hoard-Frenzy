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
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class HobbyRoomFourthPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){yield return SceneManager.LoadSceneAsync("MainMenu");FirstLevelView.EditorPreviewLevel=1;App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    [UnityTest]public IEnumerator LoadsAsFourthWithFullScreenArtworkAndIndependentItems()
    {
        yield return GameplayTestSupport.LoadLevel(4,true);yield return new WaitForSecondsRealtime(1.3f);Canvas.ForceUpdateCanvases();
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Assert.That(view,Is.Not.Null);
        var model=ClutterHuntApp.Interface.GetModel<LevelModel>();Assert.That(model.CurrentLevel,Is.EqualTo(4));Assert.That(model.RemainingCount,Is.EqualTo(100));Assert.That(model.TimeLimitSeconds,Is.EqualTo(300));
        var images=(Image[])typeof(FirstLevelView).GetField("boardItems",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        Assert.That(images.Length,Is.EqualTo(100));foreach(var image in images){Assert.That(image.sprite,Is.Not.Null);Assert.That(image.rectTransform.rect.width,Is.GreaterThan(0));}
        var bg=view.transform.Find("Study Background").GetComponent<RawImage>();Assert.That(bg.texture.width,Is.EqualTo(1254));
        var corners=new Vector3[4];bg.rectTransform.GetWorldCorners(corners);Assert.That(corners[0].x,Is.LessThanOrEqualTo(1));Assert.That(corners[2].x,Is.GreaterThanOrEqualTo(Screen.width-1));
        ScreenCapture.CaptureScreenshot("/Users/zhangshuai/Documents/ChatGPT/Hunt/UnityImport/HobbyRoom04/runtime-level04.png");yield return new WaitForSecondsRealtime(.5f);
    }
}
#endif
