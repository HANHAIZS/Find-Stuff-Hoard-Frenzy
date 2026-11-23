#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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

public sealed class BottomHudSafeAreaPlayModeTests
{
    private object previous; private Action<ClutterHuntApp> patch; private Scene loaded;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    [SetUp] public void Setup()
    {
        previous = App.GetValue(null); patch = ClutterHuntApp.OnRegisterPatch; App.SetValue(null, null);
        ClutterHuntApp.OnRegisterPatch = a => a.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if (loaded.IsValid() && loaded.isLoaded) { var clean = SceneManager.CreateScene("BottomSafeCleanup"); SceneManager.SetActiveScene(clean); yield return SceneManager.UnloadSceneAsync(loaded); }
        App.SetValue(null, previous); ClutterHuntApp.OnRegisterPatch = patch;
    }
    private IEnumerator Load(int level)
    {
        yield return SceneManager.LoadSceneAsync("Level" + level.ToString("00")); loaded = SceneManager.GetActiveScene();
        yield return new WaitForSecondsRealtime(.78f); Canvas.ForceUpdateCanvases();
    }
    private static Rect In(RectTransform target, RectTransform space)
    {
        var c = new Vector3[4]; target.GetWorldCorners(c);
        var a = (Vector2)space.InverseTransformPoint(c[0]); var b = (Vector2)space.InverseTransformPoint(c[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
    private static void Check(FirstLevelView view)
    {
        var root = (RectTransform)view.transform; var safe = (RectTransform)root.Find("Safe Area");
        var hud = (RectTransform)safe.Find("Layers/HUD"); var bar = (RectTransform)hud.Find("Tool Navigation");
        var viewport = In((RectTransform)root.Find("Study Background"), root); var usable = In(safe, root); var draw = In(bar, root);
        Assert.That(draw.yMin, Is.LessThanOrEqualTo(viewport.yMin + .1f), "Bottom navigation background must reach the physical screen edge, including the home-indicator inset.");
        Assert.That(draw.xMin, Is.LessThanOrEqualTo(viewport.xMin + .1f)); Assert.That(draw.xMax, Is.GreaterThanOrEqualTo(viewport.xMax - .1f));
        var controls = new List<Rect>();
        for (var i = 1; i <= 5; i++)
        {
            var control = i == 5 ? (RectTransform)hud.Find("Level Settings") : (RectTransform)bar.Find("Tool " + i);
            var bounds = In(control, root); controls.Add(bounds);
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(viewport.yMin), "Circular artwork stays above the physical floor: " + control.name);
            Assert.That(bounds.center.y, Is.GreaterThan(usable.yMin), "Button centers stay in the usable safe area: " + control.name);
            Assert.That(bounds.yMax - Mathf.Max(bounds.yMin, usable.yMin), Is.GreaterThan(bounds.height * .5f), "Keep the majority of each button clickable above the gesture inset: " + control.name);
            Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(usable.xMin)); Assert.That(bounds.xMax, Is.LessThanOrEqualTo(usable.xMax));
            if (i > 1) { Assert.That(bounds.center.y, Is.EqualTo(controls[0].center.y).Within(.1f)); Assert.That(bounds.xMin, Is.GreaterThan(controls[i - 2].xMax)); }
        }
        for (var i = 2; i < 5; i++) Assert.That(controls[i].center.x - controls[i - 1].center.x, Is.EqualTo(controls[1].center.x - controls[0].center.x).Within(.1f), "Five controls use equal responsive columns.");
        var tray = In((RectTransform)hud.Find("Stash Tray"), root);
        foreach (var control in controls) Assert.That(tray.yMin, Is.GreaterThan(control.yMax), "Tray clearance follows the rendered controls, not a fixed screen offset.");
    }
    private static void Click(Transform target)
    {
        var rect = (RectTransform)target; var screen = RectTransformUtility.WorldToScreenPoint(null, rect.position);
        var data = new PointerEventData(EventSystem.current) { position = screen, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits); Assert.That(hits, Is.Not.Empty);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler), Is.EqualTo(target.gameObject));
    }
    [UnityTest] public IEnumerator SevenLevelsCoverThePhysicalBottomAndKeepAllControlsInTheSafeArea()
    {
        for (var level = 1; level <= 7; level++)
        {
            yield return Load(level); var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>(); Check(view);
            if (level == 3)
            {
                var hud = view.transform.Find("Safe Area/Layers/HUD");
                for (var tool = 1; tool <= 4; tool++) Click(hud.Find("Tool Navigation/Tool " + tool));
                Click(hud.Find("Level Settings")); yield return new WaitForSecondsRealtime(.76f);
                var popup = UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>(); Assert.That(popup, Is.Not.Null);
                var safe = (RectTransform)view.transform.Find("Safe Area"); var usable = In(safe, (RectTransform)view.transform);
                var rail = (RectTransform)typeof(LevelSettingsPopupView).GetProperty("Rail", Private).GetValue(popup, null);
                foreach (var button in rail.GetComponentsInChildren<Button>()) Assert.That(In((RectTransform)button.transform, (RectTransform)view.transform).yMin, Is.GreaterThanOrEqualTo(usable.yMin), "Settings rail controls respect the same bottom inset.");
                popup.Close(); yield return new WaitForSecondsRealtime(.55f); Check(view);
            }
        }
    }
    [UnityTest] public IEnumerator BoardInputUsesTheLiveHudBoundsInsteadOfAFixedTopCutoff()
    {
        yield return Load(3); var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var hud = (RectTransform)view.transform.Find("Safe Area/Layers/HUD");
        var badge = (RectTransform)hud.Find("Order 2/Count Badge");
        var top = In(badge, hud).yMin;
        var clickPoint = RectTransformUtility.WorldToScreenPoint(null, hud.TransformPoint(new Vector2(0, top - 12f)));
        Assert.That((bool)typeof(FirstLevelView).GetMethod("CanUseBoard", Private).Invoke(view, new object[] { clickPoint, null }), Is.True, "Clear space below the real order badge remains playable after footer reflow.");
        clickPoint = RectTransformUtility.WorldToScreenPoint(null, badge.position);
        Assert.That((bool)typeof(FirstLevelView).GetMethod("CanUseBoard", Private).Invoke(view, new object[] { clickPoint, null }), Is.False, "The live order HUD still blocks board taps.");
        var tray = (RectTransform)hud.Find("Stash Tray"); clickPoint = RectTransformUtility.WorldToScreenPoint(null, tray.position);
        Assert.That((bool)typeof(FirstLevelView).GetMethod("CanUseBoard", Private).Invoke(view, new object[] { clickPoint, null }), Is.False);
    }
    [UnityTest] public IEnumerator ToolbarPaintCoversBottomPixelsDespiteTransparentSpritePadding()
    {
        yield return Load(3);
        var path = System.IO.Path.Combine(Application.temporaryCachePath, "bottom-hud-pixels-" + Guid.NewGuid().ToString("N") + ".png");
        var screenshot = new Texture2D(2, 2);
        try
        {
            ScreenCapture.CaptureScreenshot(path);
            for (var frame = 0; frame < 240 && !System.IO.File.Exists(path); frame++) yield return null;
            Assert.That(System.IO.File.Exists(path), Is.True, "The renderer must produce the requested frame.");
            yield return null; yield return null;
            ImageConversion.LoadImage(screenshot, System.IO.File.ReadAllBytes(path));
            foreach (var x in new[] { screenshot.width / 10, screenshot.width / 2, screenshot.width * 9 / 10 })
            {
                var color = screenshot.GetPixel(x, 1);
                Assert.That(color.b > .75f && color.r < .15f && color.g < .5f, Is.True, "The physical bottom must be blue, not scene background showing through transparent art padding: " + color);
            }
        }
        finally { UnityEngine.Object.Destroy(screenshot); if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
    }
    [UnityTest] public IEnumerator SafeAreaChangesReflowAnExistingHudWithoutOverlapOrAccumulatedOffsets()
    {
        yield return Load(3); var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var layout = typeof(FirstLevelView).GetField("portraitScale", Private).GetValue(view);
        ((Behaviour)layout).enabled = false; // Control the native RectTransform viewport seam without adding runtime test hooks.
        var safe = (RectTransform)view.transform.Find("Safe Area");
        foreach (var inset in new[] { new Vector4(0,.04f,0,.06f), new Vector4(.06f,.1f,.02f,.08f), Vector4.zero, new Vector4(0,.04f,0,.06f) })
        {
            safe.anchorMin = new Vector2(inset.x, inset.y); safe.anchorMax = new Vector2(1f - inset.z, 1f - inset.w);
            Canvas.ForceUpdateCanvases(); layout.GetType().GetMethod("FitSettings", Private).Invoke(layout, null); Canvas.ForceUpdateCanvases(); yield return null;
            Check(view);
            var tray = view.transform.Find("Safe Area/Layers/HUD/Stash Tray"); var previousPosition = tray.position;
            layout.GetType().GetMethod("FitSettings", Private).Invoke(layout, null); Assert.That(Vector3.Distance(tray.position, previousPosition), Is.LessThan(.01f), "Repeated layout does not drift.");
        }
    }
}
#endif
