#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using ClutterHunt;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public sealed class MenuAnimationCapture
{
    [UnityTest] public IEnumerator CaptureContinuousSelectedSurfaceMotion()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);
        var gameType=asm.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(gameType);
        var previous=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1560,"Navigation capture");
        group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
        var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
        gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
        try
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
            var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Path.Combine(Application.temporaryCachePath,"MainMenuCaptures");
            var frames=Path.Combine(folder,"AnimationFrames");Directory.CreateDirectory(frames);
            var app=ClutterHuntApp.Interface;var number=0;
            foreach(var tab in new[]{MenuTab.Home,MenuTab.Shop,MenuTab.Levels,MenuTab.Home})
            {
                app.SendCommand(new SelectMenuTabCommand(tab));
                for(var i=0;i<12;i++)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(frames,"frame-"+(number++).ToString("000")+".png"));
                    yield return new WaitForSecondsRealtime(1f/30f);
                }
            }
            Assert.That(app.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Home));
            Debug.Log("NAVIGATION_RECORDING_FRAMES "+number);
        }
        finally
        {
            gameType.GetProperty("selectedSizeIndex").SetValue(window,previous,null);
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});
        }
    }
}
#endif
