#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public partial class MenuLayoutTestCapture
{
    [UnityTest] public IEnumerator PortraitLayoutsKeepAllControlsOnScreen()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;
        var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);
        var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);
        var previous=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var dimensions in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var sizeType=asm.GetType("UnityEditor.GameViewSize");
            var modeType=asm.GetType("UnityEditor.GameViewSizeType");
            var size=Activator.CreateInstance(sizeType,Enum.Parse(modeType,"FixedResolution"),dimensions.x,dimensions.y,"Menu verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
            var count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            gameType.GetProperty("selectedSizeIndex").SetValue(window,count-1,null);window.Repaint();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            for(var i=0;i<10;i++)yield return null;
            Canvas.ForceUpdateCanvases();
            var view=UnityEngine.Object.FindObjectOfType<ClutterHunt.MainMenuView>();
            foreach(var button in view.GetComponentsInChildren<Button>())
            {
                var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
                foreach(var corner in corners)
                {
                    var screen=RectTransformUtility.WorldToScreenPoint(null,corner);
                    Assert.That(screen.x,Is.InRange(-1f,Screen.width+1f),button.name);
                    Assert.That(screen.y,Is.InRange(-1f,Screen.height+1f),button.name);
                }
            }
            Debug.Log("MENU_VIEWPORT "+Screen.width+"x"+Screen.height);
            var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Path.Combine(Application.temporaryCachePath,"MainMenuCaptures");
            Directory.CreateDirectory(folder);
            var output=Path.Combine(folder,"Unity-HOME-"+dimensions.x+"x"+dimensions.y+".png");
            ScreenCapture.CaptureScreenshot(output);
            for(var i=0;i<20;i++)yield return null;
            Debug.Log("MENU_SCREENSHOT "+output+" exists="+File.Exists(output));
            gameType.GetProperty("selectedSizeIndex").SetValue(window,previous,null);
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{count-1});
        }
        gameType.GetProperty("selectedSizeIndex").SetValue(window,previous,null);
    }
}
#endif
