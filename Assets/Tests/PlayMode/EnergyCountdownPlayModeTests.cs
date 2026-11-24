#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using GameFoundation.Core;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class EnergyCountdownPlayModeTests
{
    private sealed class Clock : IFoundationClock
    {
        public DateTimeOffset Now=new DateTimeOffset(2026,11,19,0,0,0,TimeSpan.Zero);
        public DateTimeOffset UtcNow=>Now;public float RealtimeSinceStartup=>0;
    }
    private Clock clock;
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);clock=new Clock();ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IFoundationClock>(clock);};}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("EnergyCountdownCleanup");SceneManager.SetActiveScene(cleanup);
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
    private static string Count=>Control("WalletHud/Energy/Icon/Count").GetComponent<Text>().text;
    private static string Timer=>Control("WalletHud/Energy/AmountPanel/Balance").GetComponent<Text>().text;
    [UnityTest]public IEnumerator CountAndNextPointCountdownFollowRealWalletAcrossRecoveryAndReload()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        Assert.That(Control("WalletHud/Energy/Icon/Count"),Is.Not.Null,"Remaining energy belongs inside the heart.");
        Assert.That(Count,Is.EqualTo("5"));Assert.That(Timer,Is.EqualTo("FULL"));
        var app=ClutterHuntApp.Interface;Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.True);
        Assert.That(Count,Is.EqualTo("4"));Assert.That(Timer,Is.EqualTo("15:00"));
        Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.True);
        clock.Now=clock.Now.AddSeconds(65);yield return new WaitForSecondsRealtime(1.1f);
        Assert.That(Count,Is.EqualTo("3"));Assert.That(Timer,Is.EqualTo("13:55"));
        app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));Assert.That(Count,Is.EqualTo("4"));Assert.That(Timer,Is.EqualTo("13:55"));
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;Assert.That(Timer,Is.EqualTo("13:55"));
        clock.Now=clock.Now.AddSeconds(834.8);yield return new WaitForSecondsRealtime(1.1f);Assert.That(Timer,Is.EqualTo("00:01"));
        clock.Now=clock.Now.AddSeconds(.2);yield return new WaitForSecondsRealtime(1.1f);Assert.That(Count,Is.EqualTo("5"));Assert.That(Timer,Is.EqualTo("FULL"));
        for(var i=0;i<5;i++)Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.True);
        Assert.That(Count,Is.EqualTo("0"));Assert.That(Timer,Is.EqualTo("15:00"));
        clock.Now=clock.Now.AddMinutes(15);yield return new WaitForSecondsRealtime(1.1f);
        Assert.That(Count,Is.EqualTo("1"));Assert.That(Timer,Is.EqualTo("15:00"),"Recovery must display the new deadline, not the consumed one.");
        clock.Now=clock.Now.AddMinutes(30);yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        Assert.That(Count,Is.EqualTo("3"));Assert.That(Timer,Is.EqualTo("15:00"));
        app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));Assert.That(Count,Is.EqualTo("5"));Assert.That(Timer,Is.EqualTo("FULL"));
        app.SendCommand<bool>(new SpendEnergyCommand());app.SendCommand<bool>(new SpendEnergyCommand());
        clock.Now=clock.Now.AddMinutes(15);
        Click(Control("WalletHud/Coins/Add"));yield return new WaitForSecondsRealtime(1.1f);
        Assert.That(Count,Is.EqualTo("4"));Assert.That(Timer,Is.EqualTo("15:00"),"Recovery continues while the coin plus opens Shop.");
    }
    [UnityTest]public IEnumerator CountdownAndHeartCountRenderAtBothPortraitRatios()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Energy verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<8;f++)yield return null;
                var app=ClutterHuntApp.Interface;
                while(app.GetModel<WalletModel>().Energy.Value<5)app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));
                app.SendCommand<bool>(new SpendEnergyCommand());app.SendCommand<bool>(new SpendEnergyCommand());
                clock.Now=clock.Now.AddSeconds(65);yield return new WaitForSecondsRealtime(1.1f);Canvas.ForceUpdateCanvases();
                Assert.That(Count,Is.EqualTo("3"));Assert.That(Timer,Is.EqualTo("13:55"));
                foreach(var path in new[]{"WalletHud/Energy/Icon/Count","WalletHud/Energy/AmountPanel/Balance"})
                {
                    var text=Control(path).GetComponent<Text>();Assert.That(text.font.name,Does.Contain("Mikado"));Assert.That(text.cachedTextGenerator.vertexCount,Is.GreaterThan(0));Assert.That(text.raycastTarget,Is.False);
                }
                var label=(RectTransform)Control("WalletHud/Energy/Icon/Count");var icon=(RectTransform)label.parent;
                Assert.That(label.rect.width,Is.LessThanOrEqualTo(icon.rect.width));
                var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Application.temporaryCachePath;Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"Energy-"+viewport.x+"x"+viewport.y+".png");ScreenCapture.CaptureScreenshot(file);for(var f=0;f<20;f++)yield return null;Assert.That(File.Exists(file),Is.True);
                app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));Assert.That(Count,Is.EqualTo("4"));
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
