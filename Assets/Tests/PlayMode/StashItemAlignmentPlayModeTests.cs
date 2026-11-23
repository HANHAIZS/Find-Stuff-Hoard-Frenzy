#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class StashItemAlignmentPlayModeTests
{
    private object previous;
    private Action<ClutterHuntApp> patch;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous = App.GetValue(null); patch = ClutterHuntApp.OnRegisterPatch; App.SetValue(null, null);
        ClutterHuntApp.OnRegisterPatch = a => a.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        var scene = SceneManager.GetActiveScene(); var cleanup = SceneManager.CreateScene("StashAlignmentCleanup"); SceneManager.SetActiveScene(cleanup);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        App.SetValue(null, previous); ClutterHuntApp.OnRegisterPatch = patch;
    }
    private static bool Dark(Color32 c) => c.a > 128 && c.r < 45 && c.g < 80 && c.b > 60;
    private static List<Vector2> MeasurePaintedCenters(Texture2D image)
    {
        var pixels = image.GetPixels32(); var row = image.height - 1 - 110;
        var centers = new List<Vector2>(); var start = -1;
        for (var x = 0; x < image.width; x++)
        {
            var dark = Dark(pixels[row * image.width + x]);
            if (dark && start < 0) start = x;
            if ((!dark || x == image.width - 1) && start >= 0)
            {
                if (x - start > 80)
                {
                    var centerX = (start + x) * .5f; var bestStart = 0; var bestLength = 0; var yStart = -1;
                    for (var y = 0; y < image.height; y++)
                    {
                        var inside = Dark(pixels[y * image.width + (int)centerX]);
                        if (inside && yStart < 0) yStart = y;
                        if ((!inside || y == image.height - 1) && yStart >= 0)
                        {
                            if (y - yStart > bestLength) { bestStart = yStart; bestLength = y - yStart; }
                            yStart = -1;
                        }
                    }
                    centers.Add(new Vector2(centerX, bestStart + bestLength * .5f));
                }
                start = -1;
            }
        }
        return centers;
    }
    [UnityTest] public IEnumerator SevenPaintedCellsAndPickupDestinationsAgreeInEveryLevelAndPortrait()
    {
        var source = new Texture2D(2, 2);
        ImageConversion.LoadImage(source, System.IO.File.ReadAllBytes("Assets/Sprites/UI/LevelStorage/Tray.png"));
        var centers = MeasurePaintedCenters(source); Assert.That(centers.Count, Is.EqualTo(7));
        var sourceSize = new Vector2(source.width, source.height); UnityEngine.Object.Destroy(source);
        var asm = typeof(UnityEditor.Editor).Assembly; var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null, null);
        var group = sizesType.GetProperty("currentGroup").GetValue(sizes, null); var gt = asm.GetType("UnityEditor.GameView");
        var window = UnityEditor.EditorWindow.GetWindow(gt); var original = (int)gt.GetProperty("selectedSizeIndex").GetValue(window, null);
        foreach (var viewport in new[] { new Vector2Int(720, 1560), new Vector2Int(1080, 1920) })
        {
            var size = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"), Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), viewport.x, viewport.y, "Stash alignment verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gt.GetProperty("selectedSizeIndex").SetValue(window, index, null); window.Repaint();
            try
            {
                for (var level = 1; level <= 7; level++)
                {
                    yield return SceneManager.LoadSceneAsync("Level" + level.ToString("00")); for (var f = 0; f < 10; f++) yield return null;
                    var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>(); var type = typeof(FirstLevelView);
                    var tray = (RectTransform)type.GetField("storageTray", Private).GetValue(view);
                    var effects = (RectTransform)type.GetField("effects", Private).GetValue(view);
                    var draw = tray.GetComponent<Image>().GetPixelAdjustedRect();
                    var drawHeight = Mathf.Min(draw.height, draw.width * sourceSize.y / sourceSize.x);
                    var drawSize = new Vector2(drawHeight * sourceSize.x / sourceSize.y, drawHeight);
                    for (var slot = 0; slot < 7; slot++)
                    {
                        var icon = (RectTransform)tray.Find("Slot " + (slot + 1) + "/Stored Item");
                        var expected = draw.center + Vector2.Scale(new Vector2(centers[slot].x / sourceSize.x - .5f, centers[slot].y / sourceSize.y - .5f), drawSize);
                        var actual = (Vector2)tray.InverseTransformPoint(icon.TransformPoint(icon.rect.center));
                        Assert.That(Vector2.Distance(actual, expected), Is.LessThan(.75f), "Level " + level + " painted cell " + (slot + 1) + " at " + viewport);
                        var destination = (Vector2)type.GetMethod("StashPosition", Private).Invoke(view, new object[] { slot });
                        Assert.That(Vector2.Distance(effects.TransformPoint(destination), icon.TransformPoint(icon.rect.center)), Is.LessThan(.1f), "Pickup must end at the rendered stored-item center.");
                    }
                    if (level == 2)
                    {
                        var model = ClutterHuntApp.Interface.GetModel<LevelModel>();
                        var categories = Enumerable.Range(0, model.OrderSlotCount).Select(i => model.OrderAt(i)?.category ?? -1).ToArray();
                        var ids = Enumerable.Range(0, model.Definition.placements.Length).Where(i => !categories.Contains(model.Definition.shapes[model.Definition.placements[i].shape].category)).Take(5).ToArray();
                        var stash = (List<int>)typeof(LevelModel).GetProperty("MutableStash", Private).GetValue(model, null);
                        foreach (var id in ids) { typeof(LevelModel).GetMethod("RemoveItem", Private).Invoke(model, new object[] { id }); stash.Add(id); }
                        type.GetMethod("RenderState", Private).Invoke(view, null); yield return null;
                        System.IO.Directory.CreateDirectory("/private/tmp/stash-position-fix/captures");
                        var file = "/private/tmp/stash-position-fix/captures/Aligned-" + viewport.x + "x" + viewport.y + "-" + Guid.NewGuid().ToString("N") + ".png";
                        ScreenCapture.CaptureScreenshot(file); for (var f = 0; f < 120 && !System.IO.File.Exists(file); f++) yield return null;
                        Assert.That(System.IO.File.Exists(file), Is.True);
                    }
                }
            }
            finally { gt.GetProperty("selectedSizeIndex").SetValue(window, original, null); group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index }); }
        }
    }
}
#endif
