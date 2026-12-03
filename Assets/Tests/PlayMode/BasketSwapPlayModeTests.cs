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

public sealed class BasketSwapPlayModeTests
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo AppField => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    private object previous;
    private Action<ClutterHuntApp> patch;
    private static IArchitecture App => ClutterHuntApp.Interface;
    private static FirstLevelView View => UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model => App.GetModel<LevelModel>();
    private static Transform Hud => View.transform.Find("Safe Area/Layers/HUD");
    private static Button Tool => Hud.Find("Tool Navigation/Tool 2").GetComponent<Button>();
    private static BasketSwapPlan Plan => (BasketSwapPlan)typeof(FirstLevelView).GetField("swapPlan", Private).GetValue(View);
    private static float EffectTime => (float)typeof(FirstLevelView).GetField("swapTime", Private).GetValue(View);
    private static Transform Effect => View.transform.Find("Safe Area/Layers/Effects/Basket Swap Effects");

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
        var empty = SceneManager.CreateScene("Swap cleanup");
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
        Assert.That(Effect, Is.Null, "Swap must release its transient presentation.");
        Assert.That(Model.SwapActive, Is.False);
    }

    private static void Set(string name, object value) => typeof(FirstLevelView).GetField(name, Private).SetValue(View, value);
    [UnityTest] public IEnumerator ActualSwapButtonExchangesOneRealOrderOnNewAndLegacyLevels()
    {
        foreach(var level in new[]{1,2,10})
        {
            yield return Load(level);Assert.That(Tool.interactable,Is.True,"Swap button must be available.");
            var orders=Enumerable.Range(0,Model.OrderSlotCount).Select(Model.OrderAt).ToArray();var remaining=Model.RemainingCount;
            Click(Tool.transform);var plan=Plan;Assert.That(plan,Is.Not.Null);Assert.That(Model.SwapActive,Is.True);
            Assert.That(plan.Previous,Is.SameAs(orders[plan.Slot]));Assert.That(plan.Replacement.category,Is.Not.EqualTo(plan.Previous.category));
            Assert.That(orders.Contains(plan.Replacement),Is.False);Assert.That(Model.OrderAt(plan.Slot),Is.SameAs(plan.Previous));
            Assert.That(Model.RemainingCount,Is.EqualTo(remaining));Tool.onClick.Invoke();Assert.That(Plan,Is.SameAs(plan));
            Assert.That(Effect.GetComponentsInChildren<Canvas>(true),Is.Empty);
            foreach(var graphic in Effect.GetComponentsInChildren<Graphic>(true))Assert.That(graphic.raycastTarget,Is.False);
            var elapsed=Model.ElapsedSeconds;yield return new WaitForSecondsRealtime(.55f);Assert.That(Model.ElapsedSeconds,Is.EqualTo(elapsed).Within(.04));
            yield return WaitForEffectToFinish();Assert.That(Model.OrderAt(plan.Slot),Is.SameAs(plan.Replacement));
            Assert.That(Model.CollectedAt(plan.Slot),Is.EqualTo(plan.ReplacementCollected));Assert.That(Model.RemainingCount,Is.EqualTo(remaining));
            for(var i=0;i<Model.OrderSlotCount;i++)if(i!=plan.Slot)Assert.That(Model.OrderAt(i),Is.SameAs(orders[i]));
            Assert.That(Tool.interactable,Is.True);Assert.That(Hud.Find("Tool Navigation/Tool 3").GetComponent<Button>().interactable,Is.True);
        }
    }
    [UnityTest] public IEnumerator SettingsAndBackgroundHoldBothPhasesAndDisableCancelsBeforeCommit()
    {
        yield return Load(1);Click(Tool.transform);var plan=Plan;
        yield return new WaitForSecondsRealtime(.15f);Click(Hud.Find("Level Settings"));yield return new WaitForSecondsRealtime(.4f);
        var time=EffectTime;var elapsed=Model.ElapsedSeconds;yield return new WaitForSecondsRealtime(.5f);
        Assert.That(EffectTime,Is.EqualTo(time));Assert.That(Model.OrderAt(plan.Slot),Is.SameAs(plan.Previous));Assert.That(Model.ElapsedSeconds,Is.EqualTo(elapsed));
        UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();yield return new WaitForSecondsRealtime(.6f);
        View.enabled=false;yield return null;Assert.That(Effect,Is.Null);Assert.That(Model.SwapActive,Is.False);Assert.That(Model.OrderAt(plan.Slot),Is.SameAs(plan.Previous));
        View.enabled=true;yield return null;Click(Tool.transform);
        var deadline=Time.realtimeSinceStartup+4;while(!(bool)typeof(FirstLevelView).GetField("swapCommitted",Private).GetValue(View)&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(Effect,Is.Not.Null);Click(Hud.Find("Level Settings"));yield return new WaitForSecondsRealtime(.4f);
        time=EffectTime;var skeletons=View.GetComponentsInChildren<Spine.Unity.SkeletonGraphic>().Select(g=>g.Skeleton.Time).ToArray();
        yield return new WaitForSecondsRealtime(.6f);Assert.That(EffectTime,Is.EqualTo(time));Assert.That(Effect,Is.Not.Null);
        var current=View.GetComponentsInChildren<Spine.Unity.SkeletonGraphic>().Select(g=>g.Skeleton.Time).ToArray();Assert.That(current,Is.EqualTo(skeletons));
        UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();yield return new WaitForSecondsRealtime(.5f);
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(View,new object[]{true});yield return null;time=EffectTime;
        yield return new WaitForSecondsRealtime(.4f);Assert.That(EffectTime,Is.EqualTo(time));
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(View,new object[]{false});yield return WaitForEffectToFinish();
    }
    [UnityTest] public IEnumerator MissingArtIsNoOpAndExistingFreezeDurationResumesAfterSwap()
    {
        yield return Load(1);Set("swapEffectResource","Missing/Swap");Click(Tool.transform);Assert.That(Plan,Is.Null);Assert.That(Model.SwapActive,Is.False);
        Set("swapEffectResource","Prefabs/UI/Effects/BasketSwap");Click(Hud.Find("Tool Navigation/Tool 3"));yield return new WaitForSecondsRealtime(1.6f);
        Assert.That(Model.FreezeSecondsRemaining,Is.GreaterThan(8));Click(Tool.transform);var held=Model.FreezeSecondsRemaining;
        yield return new WaitForSecondsRealtime(.6f);Assert.That(Model.FreezeSecondsRemaining,Is.EqualTo(held).Within(.04));
        yield return WaitForEffectToFinish();var after=Model.FreezeSecondsRemaining;yield return new WaitForSecondsRealtime(.3f);Assert.That(Model.FreezeSecondsRemaining,Is.LessThan(after));
    }
    [UnityTest] public IEnumerator StaticFallbackRestoresPoseOnDisableAndAllowsAnotherUse()
    {
        yield return Load(1);var baskets=(Array)typeof(FirstLevelView).GetField("spineBaskets",Private).GetValue(View);Array.Clear(baskets,0,baskets.Length);
        foreach(var graphic in View.GetComponentsInChildren<Spine.Unity.SkeletonGraphic>())graphic.gameObject.SetActive(false);
        Click(Tool.transform);var plan=Plan;var box=(RectTransform)Hud.Find("Order "+(plan.Slot+1));var home=box.anchoredPosition;
        var deadline=Time.realtimeSinceStartup+4;while(!(bool)typeof(FirstLevelView).GetField("swapCommitted",Private).GetValue(View)&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return new WaitForSecondsRealtime(.1f);Click(Hud.Find("Level Settings"));yield return new WaitForSecondsRealtime(.4f);var pos=box.anchoredPosition;
        yield return new WaitForSecondsRealtime(.4f);Assert.That(box.anchoredPosition,Is.EqualTo(pos));
        UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();View.enabled=false;yield return null;
        Assert.That(box.anchoredPosition,Is.EqualTo(home));Assert.That(box.localScale,Is.EqualTo(Vector3.one));Assert.That(Model.OrderAt(plan.Slot),Is.SameAs(plan.Replacement));
        View.enabled=true;yield return new WaitForSecondsRealtime(.6f);Click(Tool.transform);Assert.That(Effect,Is.Not.Null);yield return WaitForEffectToFinish();
    }
    [UnityTest] public IEnumerator CentralRevealScansThenLocksOnlyReservedBasketBeforeExchange()
    {
        yield return Load(1);Click(Tool.transform);var p=Plan;
        var sample=typeof(FirstLevelView).GetMethod("SampleSwapVisuals",Private);
        sample.Invoke(View,new object[]{.4f});var arrows=(RectTransform)Effect.Find("Flying Swap Arrows");
        var effects=(RectTransform)Effect.parent;var viewport=(RectTransform)View.transform;
        var center=(Vector2)effects.InverseTransformPoint(viewport.TransformPoint(viewport.rect.center));
        Assert.That(Vector2.Distance(arrows.anchoredPosition,center),Is.LessThan(10),"Arrows must first present at the viewport center.");
        Assert.That(arrows.localScale.x,Is.GreaterThan(1.3f));Assert.That(Model.OrderAt(p.Slot),Is.SameAs(p.Previous));
        sample.Invoke(View,new object[]{.55f});var sweep=Effect.Find("Basket Scan").GetComponent<Image>();var from=sweep.rectTransform.anchoredPosition;
        sample.Invoke(View,new object[]{.7f});Assert.That(sweep.rectTransform.anchoredPosition.x,Is.GreaterThan(from.x+50),"One sweep crosses the basket row.");
        sample.Invoke(View,new object[]{.82f});
        for(var slot=0;slot<3;slot++)
        {
            var glow=Effect.Find("Basket Selection "+slot).GetComponent<Image>();
            Assert.That(glow.color.a,slot==p.Slot?Is.GreaterThan(.1f):Is.LessThan(.01f),"Only the selected box stays highlighted.");
        }
        Assert.That(Model.OrderAt(p.Slot),Is.SameAs(p.Previous));
        Set("swapTime",1.0f);yield return null;Assert.That(Model.OrderAt(p.Slot),Is.SameAs(p.Previous),"Target flight must finish before order exchange.");
        yield return WaitForEffectToFinish();Assert.That(Model.OrderAt(p.Slot),Is.SameAs(p.Replacement));
    }
    [UnityTest] public IEnumerator CentralRotationIsSlowThenReturnsToNormalWithArrowsCenteredInRing()
    {
        yield return Load(1);Click(Tool.transform);var sample=typeof(FirstLevelView).GetMethod("SampleSwapVisuals",Private);
        var arrows=(RectTransform)Effect.Find("Flying Swap Arrows");var arc=(RectTransform)Effect.Find("Exchange Arcs");var glow=(RectTransform)Effect.Find("Exchange Glow");
        sample.Invoke(View,new object[]{.4f});var first=arrows.localRotation;
        sample.Invoke(View,new object[]{.6f});var slow=Quaternion.Angle(first,arrows.localRotation);var large=arrows.localScale.x;
        Assert.That(slow,Is.InRange(4f,18f),"Central arrows should rotate slowly.");
        sample.Invoke(View,new object[]{1.2f});first=arrows.localRotation;
        sample.Invoke(View,new object[]{1.4f});Assert.That(Quaternion.Angle(first,arrows.localRotation),Is.GreaterThan(slow*2));
        Assert.That(arrows.localScale.x,Is.LessThan(large));Assert.That(arrows.localScale.x,Is.EqualTo(1).Within(.01));
        foreach(var t in new[]{.4f,.95f,1.4f})
        {
            sample.Invoke(View,new object[]{t});Assert.That(Vector2.Distance(arrows.anchoredPosition,arc.anchoredPosition),Is.LessThan(.01));
            Assert.That(Vector2.Distance(arrows.anchoredPosition,glow.anchoredPosition),Is.LessThan(.01));
        }
        yield return WaitForEffectToFinish();
    }
    [UnityTest] public IEnumerator SwapFitsTwoPortraitViewports()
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
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), viewport.x, viewport.y, "Swap verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window, index, null);
            window.Repaint();
            try
            {
                yield return Load(1);
                Click(Tool.transform);
                yield return new WaitForSecondsRealtime(.4f);
                Directory.CreateDirectory("/private/tmp/clutter-swap-rotation-evidence");
                ScreenCapture.CaptureScreenshot($"/private/tmp/clutter-swap-rotation-evidence/central-{viewport.x}x{viewport.y}.png");
                yield return new WaitForSecondsRealtime(.8f);
                var magnet = (RectTransform)Effect.Find("Flying Swap Arrows");
                var corners = new Vector3[4];
                magnet.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Assert.That(corner.x, Is.InRange(0f, (float)Screen.width));
                    Assert.That(corner.y, Is.InRange(0f, (float)Screen.height));
                }
                Directory.CreateDirectory("/private/tmp/clutter-swap-rotation-evidence");
                var file = $"/private/tmp/clutter-swap-rotation-evidence/swap-{viewport.x}x{viewport.y}.png";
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
