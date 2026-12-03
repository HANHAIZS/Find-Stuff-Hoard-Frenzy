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

public sealed class MagnetToolPlayModeTests
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo AppField => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    private object previous;
    private Action<ClutterHuntApp> patch;
    private static IArchitecture App => ClutterHuntApp.Interface;
    private static FirstLevelView View => UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model => App.GetModel<LevelModel>();
    private static Transform Hud => View.transform.Find("Safe Area/Layers/HUD");
    private static Button Tool => Hud.Find("Tool Navigation/Tool 4").GetComponent<Button>();
    private static MagnetCollectionPlan Plan => (MagnetCollectionPlan)typeof(FirstLevelView).GetField("magnetPlan", Private).GetValue(View);
    private static float EffectTime => (float)typeof(FirstLevelView).GetField("magnetTime", Private).GetValue(View);
    private static Transform Effect => View.transform.Find("Safe Area/Layers/Effects/Magnet Effects");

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
        var empty = SceneManager.CreateScene("Magnet cleanup");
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
        Assert.That(Effect, Is.Null, "Magnet must release its transient presentation.");
        Assert.That(Model.MagnetActive, Is.False);
    }

    [UnityTest] public IEnumerator ChargesAtCenterThenDocksOnEachBasketCenterlineBeforeAttracting()
    {
        var randomState = UnityEngine.Random.state;
        try
        {
            for (var slot = 0; slot < 3; slot++)
            {
                yield return Load(10);
                // Control only the random selection; exercise the real HUD and presentation.
                var seed = 0;
                for (; seed < 100; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    if (UnityEngine.Random.Range(0, 3) == slot) break;
                }
                UnityEngine.Random.InitState(seed);
                Click(Tool.transform);
                Assert.That(Plan.Slot, Is.EqualTo(slot));
                var remaining = Model.RemainingCount;
                var magnet = (RectTransform)Effect.Find("Flying Magnet");
                var halo = (RectTransform)Effect.Find("Magnetic Halo");
                var glow = Effect.Find("Selected Basket Glow").GetComponent<Image>();
                var parent = (RectTransform)Effect.parent;
                var viewRect = (RectTransform)View.transform;
                var center = (Vector2)parent.InverseTransformPoint(viewRect.TransformPoint(viewRect.rect.center));
                var boxes = (RectTransform[])typeof(FirstLevelView).GetField("orderBoxes", Private).GetValue(View);
                var mouth = (Vector2)parent.InverseTransformPoint(boxes[slot].TransformPoint(new Vector3(0, 45, 0)));

                typeof(FirstLevelView).GetField("magnetTime", Private).SetValue(View, .52f);
                yield return null;
                Assert.That(Vector2.Distance(magnet.anchoredPosition, center), Is.LessThan(3), "Charge visibly at screen center before selecting the basket.");
                Assert.That(magnet.localScale.x, Is.GreaterThan(1.4f));
                Assert.That(glow.color.a, Is.Zero, "The basket is locked after central charging.");
                Assert.That(Effect.GetComponentsInChildren<Image>().Any(g => g.name.StartsWith("Attracted Item")), Is.False);

                typeof(FirstLevelView).GetField("magnetTime", Private).SetValue(View, .82f);
                yield return null;
                Assert.That(glow.color.a, Is.GreaterThan(.1f));
                Assert.That(Vector2.Distance(magnet.anchoredPosition, center), Is.LessThan(3));
                Assert.That(Effect.GetComponentsInChildren<Image>().Any(g => g.name.StartsWith("Attracted Item")), Is.False, "Items wait until docking.");

                typeof(FirstLevelView).GetField("magnetTime", Private).SetValue(View, 1.26f);
                yield return null;
                Assert.That(magnet.anchoredPosition.x, Is.EqualTo(mouth.x).Within(.05f), "No lateral offset at left, middle or right basket.");
                Assert.That(halo.anchoredPosition, Is.EqualTo(magnet.anchoredPosition), "The magnet is centered within its own halo.");
                Assert.That(glow.rectTransform.anchoredPosition.x, Is.EqualTo(mouth.x).Within(.05f));
                Assert.That(magnet.localScale.x, Is.EqualTo(1f).Within(.02f));
                Assert.That(Quaternion.Angle(magnet.localRotation, Quaternion.identity), Is.LessThan(.1f), "Preserve the supplied magnet orientation at the basket; no head-to-tail flip.");
                var flights = ((System.Collections.IEnumerable)typeof(FirstLevelView).GetField("magnetFlights", Private).GetValue(View)).Cast<object>().ToArray();
                Assert.That((bool)flights[0].GetType().GetField("Started").GetValue(flights[0]), Is.True);
                foreach (var flight in flights.Skip(1)) Assert.That((bool)flight.GetType().GetField("Started").GetValue(flight), Is.False, "Objects enter one after another.");
                Assert.That(Model.RemainingCount, Is.EqualTo(remaining), "No credit before physical landings.");
                typeof(FirstLevelView).GetMethod("StopMagnet", Private).Invoke(View, null);
                yield return null;
                Assert.That(Model.MagnetActive, Is.False);
                Assert.That(Model.RemainingCount, Is.EqualTo(remaining));
            }
        }
        finally { UnityEngine.Random.state = randomState; }
    }

    [UnityTest] public IEnumerator ActualMagnetButtonFillsOneBasketWithRealItemsOnNewAndLegacyLevels()
    {
        foreach (var level in new[] { 1, 2, 10 })
        {
            yield return Load(level);
            Assert.That(Tool.interactable, Is.True);
            Assert.That(Tool.transform.Find("Icon").GetComponent<Image>().sprite.name, Is.EqualTo("Magnet"));
            var remaining = Model.RemainingCount;
            Click(Tool.transform);
            var plan = Plan;
            Assert.That(plan, Is.Not.Null);
            Assert.That(Model.MagnetActive, Is.True);
            Assert.That(Tool.interactable, Is.False);
            Assert.That(Model.RemainingCount, Is.EqualTo(remaining), "Animation reserves real instances before committing.");
            Tool.onClick.Invoke();
            Assert.That(Plan, Is.SameAs(plan));
            var clock = Model.ElapsedSeconds;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(Model.ElapsedSeconds, Is.EqualTo(clock).Within(.02));
            Assert.That(Effect.Find("Flying Magnet"), Is.Not.Null);
            Assert.That(Effect.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);
            Assert.That(Effect.GetComponentsInChildren<Canvas>(true), Is.Empty);
            Assert.That(Effect.GetComponentsInChildren<Image>().Any(g => g.name.StartsWith("Attracted Item")), Is.True);
            if (level == 1)
            {
                Directory.CreateDirectory("/private/tmp/clutter-magnet-evidence");
                ScreenCapture.CaptureScreenshot("/private/tmp/clutter-magnet-evidence/attracting.png");
                Click(Hud.Find("Level Settings"));
                yield return new WaitForSecondsRealtime(.8f);
                Assert.That(UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().IsOpen, Is.True);
                var time = EffectTime;
                yield return new WaitForSecondsRealtime(.3f);
                Assert.That(EffectTime, Is.EqualTo(time));
                Assert.That(Model.ElapsedSeconds, Is.EqualTo(clock).Within(.02));
                UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();
            }
            yield return WaitForEffectToFinish();
            Assert.That(Model.RemainingCount, Is.EqualTo(remaining - plan.Items.Count));
            Assert.That(Model.OrderAt(plan.Slot), Is.Not.SameAs(plan.Order));
            foreach (var item in plan.Items) Assert.That(Model.HasItem(item), Is.False);
            Assert.That(Tool.interactable, Is.True);
            Assert.That(Hud.Find("Tool Navigation/Tool 3").GetComponent<Button>().interactable, Is.True);
        }
    }

    [UnityTest] public IEnumerator DisableRestoresReservedItemsAndAllowsAnotherActivation()
    {
        yield return Load(1);
        var remaining = Model.RemainingCount;
        Click(Tool.transform);
        var cancelled = Plan;
        yield return new WaitForSecondsRealtime(1.5f);
        View.enabled = false;
        yield return null;
        Assert.That(Model.MagnetActive, Is.False);
        Assert.That(Model.RemainingCount, Is.EqualTo(remaining));
        Assert.That(Model.OrderAt(cancelled.Slot), Is.SameAs(cancelled.Order));
        var boardImages = (Image[])typeof(FirstLevelView).GetField("boardItems", Private).GetValue(View);
        foreach (var item in cancelled.Items) Assert.That(boardImages[item].gameObject.activeSelf, Is.True);
        View.enabled = true;
        yield return null;
        Click(Tool.transform);
        var next = Plan;
        Assert.That(next, Is.Not.Null);
        Assert.That(next, Is.Not.SameAs(cancelled));
        Assert.That(App.SendCommand<bool>(new CompleteMagnetCollectionCommand(cancelled)), Is.False);
        yield return WaitForEffectToFinish();
        Assert.That(Model.RemainingCount, Is.EqualTo(remaining - next.Items.Count));
    }

    [UnityTest] public IEnumerator HitchStillSamplesEveryLandingAndSettingsPauseBasketReplacement()
    {
        yield return Load(1);
        Click(Tool.transform);
        // Simulate a foreground hitch that skipped the flight's remaining timeline.
        typeof(FirstLevelView).GetField("magnetTime", Private).SetValue(View, 100f);
        yield return null;
        var flights = (System.Collections.IEnumerable)typeof(FirstLevelView).GetField("magnetFlights", Private).GetValue(View);
        foreach (var flight in flights)
            Assert.That((bool)flight.GetType().GetField("Landed").GetValue(flight), Is.True, "Every real item must visually land before commit.");
        Assert.That((bool)typeof(FirstLevelView).GetField("magnetCommitted", Private).GetValue(View), Is.True);
        Click(Hud.Find("Level Settings"));
        yield return new WaitForSecondsRealtime(.8f);
        Assert.That(Effect, Is.Not.Null, "Basket replacement must not finish behind Settings.");
        UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();
        yield return WaitForEffectToFinish();
    }

    [UnityTest] public IEnumerator StaticBasketFallbackAlsoWaitsForLandingAndPausesInSettings()
    {
        yield return Load(1);
        var baskets = (Array)typeof(FirstLevelView).GetField("spineBaskets", Private).GetValue(View);
        Array.Clear(baskets, 0, baskets.Length);
        foreach (var graphic in Hud.GetComponentsInChildren<Spine.Unity.SkeletonGraphic>()) graphic.gameObject.SetActive(false);
        Click(Tool.transform);
        var slot = Plan.Slot;
        var box = (RectTransform)Hud.Find("Order " + (slot + 1));
        var home = box.anchoredPosition;
        typeof(FirstLevelView).GetField("magnetTime", Private).SetValue(View, 100f);
        yield return null;
        Assert.That((bool)typeof(FirstLevelView).GetField("magnetCommitted", Private).GetValue(View), Is.True);
        Assert.That(Effect, Is.Not.Null, "Fallback landing remains owned by the magnet sequence.");
        Click(Hud.Find("Level Settings"));
        yield return new WaitForSecondsRealtime(.8f);
        Assert.That(Effect, Is.Not.Null);
        UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>().Close();
        View.enabled = false;
        yield return null;
        Assert.That(box.localScale, Is.EqualTo(Vector3.one), "Disabling during fallback impact restores its normal pose.");
        Assert.That(box.anchoredPosition, Is.EqualTo(home));
        View.enabled = true;
        yield return new WaitForSecondsRealtime(.6f);
        Assert.That(Effect, Is.Null);
        Click(Tool.transform);
        yield return WaitForEffectToFinish();
    }

    [UnityTest] public IEnumerator MagnetFitsTwoPortraitViewports()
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
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), viewport.x, viewport.y, "Magnet verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window, index, null);
            window.Repaint();
            try
            {
                yield return Load(1);
                Click(Tool.transform);
                yield return new WaitForSecondsRealtime(.52f);
                Directory.CreateDirectory("/private/tmp/clutter-magnet-center-evidence");
                ScreenCapture.CaptureScreenshot($"/private/tmp/clutter-magnet-center-evidence/charge-{viewport.x}x{viewport.y}.png");
                yield return new WaitForSecondsRealtime(.30f);
                ScreenCapture.CaptureScreenshot($"/private/tmp/clutter-magnet-center-evidence/lock-{viewport.x}x{viewport.y}.png");
                yield return new WaitForSecondsRealtime(.68f);
                var magnet = (RectTransform)Effect.Find("Flying Magnet");
                var boxes = (RectTransform[])typeof(FirstLevelView).GetField("orderBoxes", Private).GetValue(View);
                Assert.That(magnet.position.x, Is.EqualTo(boxes[Plan.Slot].position.x).Within(.1f));
                var corners = new Vector3[4];
                magnet.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Assert.That(corner.x, Is.InRange(0f, (float)Screen.width));
                    Assert.That(corner.y, Is.InRange(0f, (float)Screen.height));
                }
                Directory.CreateDirectory("/private/tmp/clutter-magnet-evidence");
                var file = $"/private/tmp/clutter-magnet-center-evidence/magnet-{viewport.x}x{viewport.y}.png";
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

    [UnityTest] public IEnumerator MissingArtDoesNotReserveAndFreezeHoldSurvivesMagnet()
    {
        yield return Load(1);
        var resource = typeof(FirstLevelView).GetField("magnetEffectResource", Private);
        resource.SetValue(View, "MissingMagnet");
        Click(Tool.transform);
        Assert.That(Model.MagnetActive, Is.False);
        Assert.That(Tool.interactable, Is.True);
        var hint = View.transform.Find("Safe Area/Layers/Toasts/Hint");
        Assert.That(hint.GetComponentInChildren<Text>().text, Does.Contain("unavailable"));
        resource.SetValue(View, "Prefabs/UI/Effects/Magnet");
        Click(Hud.Find("Tool Navigation/Tool 3"));
        yield return new WaitForSecondsRealtime(1.6f);
        Assert.That(Model.FreezeSecondsRemaining, Is.GreaterThan(8));
        Click(Tool.transform);
        var held = Model.FreezeSecondsRemaining;
        Assert.That(Plan, Is.Not.Null);
        yield return new WaitForSecondsRealtime(.7f);
        Assert.That(Model.FreezeSecondsRemaining, Is.EqualTo(held).Within(.03));
        yield return WaitForEffectToFinish();
        // The editor may lose OS focus while viewport captures run. Exercise the
        // actual focus callbacks explicitly: background holds, foreground resumes.
        var focus = typeof(FirstLevelView).GetMethod("OnApplicationFocus", Private);
        focus.Invoke(View, new object[] { false });
        var after = Model.FreezeSecondsRemaining;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.That(Model.FreezeSecondsRemaining, Is.EqualTo(after).Within(.01));
        focus.Invoke(View, new object[] { true });
        yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Model.FreezeSecondsRemaining, Is.LessThan(after));
    }
}
#endif
