#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SettingsRailRefinementCapture
{
    private object previous; private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        Time.timeScale=1;
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("RailCaptureCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    [UnityTest]public IEnumerator CaptureRailAndKeepInputBlockedUntilDismissal()
    {
        var asm=typeof(Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        const string folder="/private/tmp/clutter-settings-refinement";Directory.CreateDirectory(folder);
        foreach(var vp in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),vp.x,vp.y,"Rail refinement");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("Level01");yield return new WaitForSecondsRealtime(.7f);
                var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var hud=view.transform.Find("Safe Area/Layers/HUD");
                var originalGear=hud.Find("Level Settings");var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();
                originalGear.GetComponent<Button>().onClick.Invoke();
                var popup=UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();var motion=popup.GetComponent<UiPopupMotion>();
                var rail=popup.transform.Find("PopupContent");var gear=(RectTransform)rail.Find("Close");
                Assert.That(originalGear.gameObject.activeSelf,Is.False);
                var start=Time.unscaledTime;
                for(var frame=0;frame<9;frame++)
                {
                    while(Time.unscaledTime-start<frame*.1f)yield return null;
                    ScreenCapture.CaptureScreenshot(folder+"/Open-"+vp.x+"-"+frame+".png");yield return null;yield return null;
                }
                Assert.That(Quaternion.Angle(gear.localRotation,Quaternion.Euler(0,0,-90)),Is.LessThan(.01f));
                Assert.That(Vector3.Distance(gear.position,originalGear.position),Is.LessThan(.1f));
                foreach(var name in new[]{"Exit","Music","Haptics","Sound"})
                    Assert.That(rail.Find(name).GetComponent<Button>().IsInteractable(),Is.True,name);
                var settings=ClutterHuntApp.Interface.GetModel<UserSettingsModel>();var music=settings.Music.Value;
                rail.Find("Music").GetComponent<Button>().onClick.Invoke();Assert.That(settings.Music.Value,Is.EqualTo(!music));
                popup.Close();yield return new WaitForSecondsRealtime(.3f);
                Assert.That(menu.SettingsOpen.Value,Is.True,"Gate survives fade-out until all rows retire");
                Assert.That(originalGear.gameObject.activeSelf,Is.False);
                Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts,Is.False);
                popup.Open(null);Assert.That(popup.IsOpen,Is.False,"A closing rail cannot reenter");
                yield return new WaitForSecondsRealtime(.23f);
                Assert.That(menu.SettingsOpen.Value,Is.False);Assert.That(originalGear.gameObject.activeSelf,Is.True);
                Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts,Is.True);
                originalGear.GetComponent<Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.76f);
                Assert.That(UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>(),Is.SameAs(popup));
                Assert.That(settings.Music.Value,Is.EqualTo(!music));
                view.enabled=false;yield return null;
                Assert.That(menu.SettingsOpen.Value,Is.False);Assert.That(popup.gameObject.activeSelf,Is.False);
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
