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
public sealed class SettingsPopupCapture
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("SettingsCaptureCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    [UnityTest]public IEnumerator SettingsAndOffStatesFitBothPortraitViewports()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Path.Combine(Application.temporaryCachePath,"SettingsCaptures");Directory.CreateDirectory(folder);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Settings preview");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
                var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();
                menu.transform.Find("Content/Layers/Pages/SafeArea/SettingsButton").GetComponent<Button>().onClick.Invoke();
                for(var i=0;i<4;i++)yield return null;
                var popup=UnityEngine.Object.FindObjectOfType<SettingsPopupView>();var data=ClutterHuntApp.Interface.GetModel<UserSettingsModel>();
                if(!data.Music.Value)ClutterHuntApp.Interface.SendCommand(new ToggleUserSettingCommand(UserSetting.Music));
                if(!data.Sound.Value)ClutterHuntApp.Interface.SendCommand(new ToggleUserSettingCommand(UserSetting.Sound));
                if(!data.Haptics.Value)ClutterHuntApp.Interface.SendCommand(new ToggleUserSettingCommand(UserSetting.Haptics));
                Canvas.ForceUpdateCanvases();
                foreach(var button in popup.GetComponentsInChildren<Button>())
                {
                    var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
                    foreach(var corner in corners)
                    {
                        var pt=RectTransformUtility.WorldToScreenPoint(null,corner);
                        Assert.That(pt.x,Is.InRange(0f,Screen.width),button.name);Assert.That(pt.y,Is.InRange(0f,Screen.height),button.name);
                    }
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Setting-"+viewport.x+"x"+viewport.y+".png"));for(var i=0;i<12;i++)yield return null;
                foreach(var kind in new[]{UserSetting.Music,UserSetting.Sound,UserSetting.Haptics})ClutterHuntApp.Interface.SendCommand(new ToggleUserSettingCommand(kind));
                yield return null;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Setting-Off-"+viewport.x+"x"+viewport.y+".png"));for(var i=0;i<12;i++)yield return null;
                Assert.That(data.Music.Value||data.Sound.Value||data.Haptics.Value,Is.False);
                var slash=popup.transform.Find("PopupContent/Inset/Music/Off").GetComponent<SettingsOffSlash>();
                var mesh=slash.canvasRenderer.GetMesh();
                Assert.That(mesh,Is.Not.Null);Assert.That(mesh.vertexCount,Is.GreaterThan(0));
                var screenshot=new Texture2D(2,2);screenshot.LoadImage(File.ReadAllBytes(Path.Combine(folder,"Setting-Off-"+viewport.x+"x"+viewport.y+".png")));
                var musicRect=(RectTransform)popup.transform.Find("PopupContent/Inset/Music");
                var center=RectTransformUtility.WorldToScreenPoint(null,musicRect.TransformPoint(musicRect.rect.center));var redPixels=0;
                for(var x=(int)center.x-40;x<(int)center.x+40;x++)for(var y=(int)center.y-40;y<(int)center.y+40;y++)
                {
                    var color=screenshot.GetPixel(x,y);if(color.r>0.6f&&color.g<0.3f&&color.b<0.3f)redPixels++;
                }
                UnityEngine.Object.Destroy(screenshot);
                Assert.That(redPixels,Is.GreaterThan(100),"The OFF state needs a visible red diagonal, not just an active empty object.");
                popup.Close();yield return new WaitForSecondsRealtime(.18f);
            }
            finally
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});
            }
        }
    }
}
#endif
