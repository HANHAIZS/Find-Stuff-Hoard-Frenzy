#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

public sealed class FanReturnPlayModeTests
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo AppField => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    private object previous;
    private Action<ClutterHuntApp> patch;
    private static IArchitecture App => ClutterHuntApp.Interface;
    private static FirstLevelView View => UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model => App.GetModel<LevelModel>();
    private static Transform Hud => View.transform.Find("Safe Area/Layers/HUD");
    private static Button Tool => Hud.Find("Tool Navigation/Tool 1").GetComponent<Button>();
    private static FanReturnPlan Plan => (FanReturnPlan)typeof(FirstLevelView).GetField("fanPlan", Private).GetValue(View);
    private static float EffectTime => (float)typeof(FirstLevelView).GetField("fanTime", Private).GetValue(View);
    private static Transform Effect => View.transform.Find("Safe Area/Layers/Effects/Fan Effects");

    [SetUp] public void Setup()
    {
        previous = AppField.GetValue(null);
        patch = ClutterHuntApp.OnRegisterPatch;
        AppField.SetValue(null, null);
        ClutterHuntApp.OnRegisterPatch = a => a.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }

    [UnityTearDown] public IEnumerator Cleanup()
    {
        var scene = SceneManager.GetActiveScene();
        var empty = SceneManager.CreateScene("Fan cleanup");
        SceneManager.SetActiveScene(empty);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        AppField.SetValue(null, previous);
        ClutterHuntApp.OnRegisterPatch = patch;
    }

    private static void Click(Transform target)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)target;
        var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)), button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.That(hits, Is.Not.Empty, target.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.EqualTo(target.gameObject));
    }

    private static IEnumerator Load(int level)
    {
        yield return GameplayTestSupport.LoadLevel(level);
        for (var i = 0; i < 12; i++) yield return null;
    }

    private static IEnumerator WaitForEffectToFinish()
    {
        var deadline = Time.realtimeSinceStartup + 8;
        while (Effect != null && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(Effect, Is.Null, "Fan must release its transient presentation.");
        Assert.That(Model.FanActive, Is.False);
    }

    private static void Set(string name, object value) => typeof(FirstLevelView).GetField(name, Private).SetValue(View, value);
    private static Image[] Board => (Image[])typeof(FirstLevelView).GetField("boardItems",Private).GetValue(View);
    private static void SeedStash(int count)
    {
        var stash=(List<int>)typeof(LevelModel).GetProperty("MutableStash",Private).GetValue(Model);
        for(var i=0;i<count;i++) {typeof(LevelModel).GetMethod("RemoveItem",Private).Invoke(Model,new object[]{i});stash.Add(i);}
        typeof(FirstLevelView).GetMethod("RenderState",Private).Invoke(View,null);
    }
    [UnityTest] public IEnumerator ActualFanReturnsZeroOneTwoAndNewestThreeOnNewAndLegacyLevels()
    {
        foreach(var sample in new[]{new[]{1,0},new[]{1,1},new[]{2,2},new[]{10,5}})
        {
            yield return Load(sample[0]);SeedStash(sample[1]);Assert.That(Tool.interactable,Is.True,"Fan button must be available.");
            var remaining=Model.RemainingCount;var orders=Enumerable.Range(0,Model.OrderSlotCount).Select(Model.OrderAt).ToArray();
            var counts=Enumerable.Range(0,Model.OrderSlotCount).Select(Model.CollectedAt).ToArray();
            var positions=Board.Select(b=>b.rectTransform.localPosition).ToArray();var scales=Board.Select(b=>b.rectTransform.localScale).ToArray();var rotations=Board.Select(b=>b.rectTransform.localRotation).ToArray();
            Click(Tool.transform);var p=Plan;Assert.That(p,Is.Not.Null);Assert.That(p.Items.Count,Is.EqualTo(Math.Min(3,sample[1])));Assert.That(Model.FanActive,Is.True);
            Tool.onClick.Invoke();Assert.That(Plan,Is.SameAs(p));Assert.That(Model.RemainingCount,Is.EqualTo(remaining));
            Assert.That(Effect.GetComponentsInChildren<Canvas>(true),Is.Empty);foreach(var g in Effect.GetComponentsInChildren<Graphic>(true))Assert.That(g.raycastTarget,Is.False);
            yield return new WaitForSecondsRealtime(.8f);Assert.That(Model.RemainingCount,Is.EqualTo(remaining));
            var body=Effect.Find("Flying Fan/Body");var blade=Effect.Find("Flying Fan/Blade");var bodyRotation=body.localRotation;var bladeRotation=blade.localRotation;
            yield return new WaitForSecondsRealtime(.12f);Assert.That(body.localRotation,Is.EqualTo(bodyRotation));Assert.That(Quaternion.Angle(blade.localRotation,bladeRotation),Is.GreaterThan(1));
            yield return WaitForEffectToFinish();Assert.That(Model.RemainingCount,Is.EqualTo(remaining+p.Items.Count));Assert.That(Model.Stash,Is.EqualTo(Enumerable.Range(0,Math.Max(0,sample[1]-3))));
            foreach(var item in p.Items) {Assert.That(Model.HasItem(item),Is.True);Assert.That(Board[item].gameObject.activeSelf,Is.True);Assert.That(Board[item].rectTransform.localPosition,Is.EqualTo(positions[item]));Assert.That(Board[item].rectTransform.localScale,Is.EqualTo(scales[item]));Assert.That(Board[item].rectTransform.localRotation,Is.EqualTo(rotations[item]));}
            for(var i=0;i<Model.OrderSlotCount;i++){Assert.That(Model.OrderAt(i),Is.SameAs(orders[i]));Assert.That(Model.CollectedAt(i),Is.EqualTo(counts[i]));}
            Assert.That(Tool.interactable,Is.True);
        }
    }
    [UnityTest] public IEnumerator ModalBackgroundAndDisablePreserveStashAndReleaseAllVisuals()
    {
        yield return Load(1);SeedStash(3);Click(Tool.transform);yield return new WaitForSecondsRealtime(.6f);
        Click(Hud.Find("Level Settings"));yield return new WaitForSecondsRealtime(.4f);var time=EffectTime;var elapsed=Model.ElapsedSeconds;var blade=Effect.Find("Flying Fan/Blade").localRotation;
        yield return new WaitForSecondsRealtime(.5f);Assert.That(EffectTime,Is.EqualTo(time));Assert.That(Model.ElapsedSeconds,Is.EqualTo(elapsed));Assert.That(Effect.Find("Flying Fan/Blade").localRotation,Is.EqualTo(blade));
        UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();yield return new WaitForSecondsRealtime(.35f);
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(View,new object[]{true});yield return null;time=EffectTime;yield return new WaitForSecondsRealtime(.3f);Assert.That(EffectTime,Is.EqualTo(time));
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(View,new object[]{false});View.enabled=false;yield return null;
        Assert.That(Effect,Is.Null);Assert.That(Model.FanActive,Is.False);Assert.That(Model.Stash,Is.EqualTo(new[]{0,1,2}));
        for(var i=0;i<3;i++){Assert.That(Board[i].gameObject.activeSelf,Is.False);Assert.That(Hud.Find("Stash Tray/Slot "+(i+1)+"/Stored Item").gameObject.activeSelf,Is.True);}
        View.enabled=true;yield return null;Click(Tool.transform);yield return WaitForEffectToFinish();Assert.That(Model.Stash,Is.Empty);
    }
    [UnityTest] public IEnumerator MissingArtIsNoOpAndFreezeHoldResumesAfterEmptyFan()
    {
        yield return Load(1);Set("fanEffectResource","Missing/Fan");Click(Tool.transform);Assert.That(Plan,Is.Null);Assert.That(Model.FanActive,Is.False);
        Set("fanEffectResource","Prefabs/UI/Effects/Fan");Click(Hud.Find("Tool Navigation/Tool 3"));yield return new WaitForSecondsRealtime(1.6f);Assert.That(Model.FreezeSecondsRemaining,Is.GreaterThan(8));
        Click(Tool.transform);var held=Model.FreezeSecondsRemaining;Assert.That(Plan.Items,Is.Empty);yield return new WaitForSecondsRealtime(.6f);Assert.That(Model.FreezeSecondsRemaining,Is.EqualTo(held).Within(.04));
        yield return WaitForEffectToFinish();var after=Model.FreezeSecondsRemaining;yield return new WaitForSecondsRealtime(.3f);Assert.That(Model.FreezeSecondsRemaining,Is.LessThan(after));
    }
    [UnityTest] public IEnumerator FinalSampleRestoresEveryFlightAndOffscreenPathKeepsCameraStill()
    {
        yield return Load(1);SeedStash(3);var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(View);var pan=board.anchoredPosition;
        Board[0].rectTransform.anchoredPosition=new Vector2(10000,10000);var original=Board[0].rectTransform.anchoredPosition;
        Click(Tool.transform);Set("fanTime",100f);yield return WaitForEffectToFinish();Assert.That(Model.Stash,Is.Empty);
        Assert.That(Model.RemainingCount,Is.EqualTo(Model.Definition.placements.Length));Assert.That(Board[0].rectTransform.anchoredPosition,Is.EqualTo(original));Assert.That(board.anchoredPosition,Is.EqualTo(pan));
        Click(Tool.transform);Assert.That(Plan,Is.Not.Null);Assert.That(Plan.Items,Is.Empty);yield return WaitForEffectToFinish();
    }
    [UnityTest] public IEnumerator CancellingAfterLandingPreviewRestoresStashWithoutDuplicatingBoardItems()
    {
        yield return Load(1);SeedStash(3);Click(Tool.transform);Set("fanTime",1.85f);yield return null;yield return null;
        Assert.That(Board[2].gameObject.activeSelf,Is.True,"First arrival should preview in true board order.");Assert.That(Model.HasItem(2),Is.False,"Preview must not commit early.");
        View.enabled=false;yield return null;Assert.That(Model.Stash,Is.EqualTo(new[]{0,1,2}));
        for(var i=0;i<3;i++){Assert.That(Model.HasItem(i),Is.False);Assert.That(Board[i].gameObject.activeSelf,Is.False);}
        View.enabled=true;yield return null;Click(Tool.transform);yield return WaitForEffectToFinish();Assert.That(Model.Stash,Is.Empty);
    }
    [UnityTest] public IEnumerator TerminalRoundChangeCancelsWithoutReturningReservedItems()
    {
        foreach(var terminal in new[]{LevelStatus.Failed,LevelStatus.Won})
        {
            yield return Load(1);SeedStash(2);Click(Tool.transform);
            typeof(LevelModel).GetProperty("Status").SetValue(Model,terminal);yield return new WaitForSecondsRealtime(.3f);
            Assert.That(Effect,Is.Null,"A terminal round must not leave the fan presentation busy forever.");Assert.That(Model.FanActive,Is.False);Assert.That(Model.Stash,Is.EqualTo(new[]{0,1}));
        }
    }
    [UnityTest] public IEnumerator WindStreamsUpwardAfterCentralCharge()
    {
        yield return Load(1);SeedStash(3);Click(Tool.transform);
        var sample=typeof(FirstLevelView).GetMethod("SampleFanVisuals",Private);
        sample.Invoke(View,new object[]{1.0f});
        var fan=(RectTransform)Effect.Find("Flying Fan");var fanPosition=fan.anchoredPosition;
        var effects=(RectTransform)Effect.parent;var tray=(RectTransform)Hud.Find("Stash Tray");
        var trayY=effects.InverseTransformPoint(tray.TransformPoint(tray.rect.center)).y;
        Assert.That(fanPosition.y,Is.GreaterThan(trayY+100),"Fan is above the stash during its central charge.");
        var winds=Effect.GetComponentsInChildren<Image>().Where(i=>i.name.StartsWith("Fan Gust")).ToArray();
        foreach(var wind in winds)Assert.That(wind.rectTransform.TransformVector(Vector3.right).y,Is.GreaterThan(0),"Every gust points upward.");
        var first=winds[0].rectTransform.anchoredPosition;
        sample.Invoke(View,new object[]{1.05f});
        Assert.That(winds[0].rectTransform.anchoredPosition.y,Is.GreaterThan(first.y+5),"Wind travels upward instead of oscillating downward.");
        Assert.That(fan.anchoredPosition,Is.EqualTo(fanPosition));
        yield return WaitForEffectToFinish();
    }
    [UnityTest] public IEnumerator CentralChargePrecedesUpwardItemLaunchAndReturnsToToolbar()
    {
        yield return Load(1);SeedStash(3);Click(Tool.transform);var p=Plan;
        yield return new WaitForSecondsRealtime(.5f);
        var fan=(RectTransform)Effect.Find("Flying Fan");var effects=(RectTransform)Effect.parent;
        var viewport=(RectTransform)View.transform;var center=(Vector2)effects.InverseTransformPoint(viewport.TransformPoint(viewport.rect.center));
        Assert.That(Vector2.Distance(fan.anchoredPosition,center),Is.LessThan(12),"Fan must finish its fly-in at viewport center.");
        Assert.That(fan.localScale.x,Is.GreaterThan(1.3f),"Center arrival has a brief enlarged hero pose.");
        var ring=Effect.Find("Central Wind Ring").GetComponent<Image>();Assert.That(ring.color.a,Is.GreaterThan(.1f));Assert.That(ring.raycastTarget,Is.False);
        var ghost=(RectTransform)Effect.Find("Returning Item "+p.Items[0]);Assert.That(ghost.gameObject.activeSelf,Is.False,"Items wait for charge and field connection.");
        var source=Hud.Find("Stash Tray/Slot 3/Stored Item") as RectTransform;var fromY=effects.InverseTransformPoint(source.TransformPoint(source.rect.center)).y;
        Set("fanTime",1.08f);yield return null;yield return null;Assert.That(ghost.anchoredPosition.y,Is.GreaterThan(fromY+12),"Launch lifts the newest item.");
        Set("fanTime",2.12f);yield return null;yield return null;Assert.That(fan.localScale.x,Is.LessThan(1.2f),"Ending fan shrinks toward its toolbar button.");
        yield return WaitForEffectToFinish();Assert.That(Tool.transform.Find("Icon").GetComponent<Image>().color,Is.EqualTo(Color.white));
    }
    [UnityTest] public IEnumerator FanFitsTwoPortraitViewports()
    {
        var assembly = typeof(UnityEditor.Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null, null);
        var group = sizesType.GetProperty("currentGroup").GetValue(sizes, null);
        var gameType = assembly.GetType("UnityEditor.GameView");
        var window = UnityEditor.EditorWindow.GetWindow(gameType);
        var original = (int)gameType.GetProperty("selectedSizeIndex").GetValue(window, null);
        foreach (var viewport in new[] { new Vector2Int(720, 1560), new Vector2Int(1080, 1920) })
        {
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), viewport.x, viewport.y, "Fan verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window, index, null);
            window.Repaint();
            try
            {
                yield return Load(1);
                SeedStash(3);
                Click(Tool.transform);
                yield return new WaitForSecondsRealtime(1.0f);
                var magnet = (RectTransform)Effect.Find("Flying Fan");
                var corners = new Vector3[4];
                magnet.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Assert.That(corner.x, Is.InRange(0f, (float)Screen.width));
                    Assert.That(corner.y, Is.InRange(0f, (float)Screen.height));
                }
                Directory.CreateDirectory("/private/tmp/clutter-fan-center-evidence");
                var file = $"/private/tmp/clutter-fan-center-evidence/fan-{viewport.x}x{viewport.y}.png";
                ScreenCapture.CaptureScreenshot(file);
                for (var frame = 0; frame < 5; frame++) yield return null;
                Assert.That(File.Exists(file), Is.True);
                yield return WaitForEffectToFinish();
            }
            finally
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window, original, null);
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
            }
        }
    }

}
#endif
