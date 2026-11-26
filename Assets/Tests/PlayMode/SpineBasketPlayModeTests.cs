using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using Spine.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SpineBasketPlayModeTests
{
    private object previous;
    private Action<ClutterHuntApp> previousPatch;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo AppField => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous = AppField.GetValue(null); previousPatch = ClutterHuntApp.OnRegisterPatch; AppField.SetValue(null, null);
        ClutterHuntApp.OnRegisterPatch = a => a.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        var active = SceneManager.GetActiveScene(); var cleanup = SceneManager.CreateScene("SpineCleanup"); SceneManager.SetActiveScene(cleanup);
        if (active.IsValid() && active.isLoaded) yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null, previous); ClutterHuntApp.OnRegisterPatch = previousPatch;
    }

    [UnityTest] public IEnumerator DistinctCategoryColorsChangeOnlyAsTheReplacementEnters()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.6f);
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var hud=view.transform.Find("Safe Area/Layers/HUD");
        var graphics=hud.GetComponentsInChildren<SkeletonGraphic>();
        Assert.That(graphics.Select(g=>g.Skeleton.Skin.Name).Distinct().Count(),Is.EqualTo(3));
        var initial=graphics[0].Skeleton.Skin.Name;var label=hud.Find("Order 1/Category").GetComponent<Text>();var oldText=label.text;
        var badge=(RectTransform)hud.Find("Order 1/Count Badge");var initialY=badge.anchoredPosition.y;
        var model=ClutterHuntApp.Interface.GetModel<LevelModel>();
        typeof(LevelModel).GetMethod("Advance",Private).Invoke(model,new object[]{0});
        typeof(FirstLevelView).GetMethod("ReceiveBasketOrder",Private).Invoke(view,new object[]{0,true});
        yield return new WaitForSecondsRealtime(.15f);
        Assert.That(graphics[0].AnimationState.GetCurrent(0).Animation.Name,Is.EqualTo("qi"));
        Assert.That(graphics[0].Skeleton.Skin.Name,Is.EqualTo(initial));Assert.That(label.text,Is.EqualTo(oldText));
        Assert.That(badge.anchoredPosition.y,Is.GreaterThan(initialY+10f),"Old label and badge travel with the departing basket");
        var deadline=Time.realtimeSinceStartup+2;
        while(graphics[0].AnimationState.GetCurrent(0).Animation.Name=="qi"&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(graphics[0].AnimationState.GetCurrent(0).Animation.Name,Is.EqualTo("luo"));
        Assert.That(graphics[0].Skeleton.Skin.Name,Is.Not.EqualTo(initial));Assert.That(label.text,Is.Not.EqualTo(oldText));
        Assert.That(graphics.Select(g=>g.Skeleton.Skin.Name).Distinct().Count(),Is.EqualTo(3));
        yield return new WaitForSecondsRealtime(.6f);
        Assert.That(badge.anchoredPosition.y,Is.EqualTo(initialY).Within(.1f),"Arrival returns the count badge to its authored anchor");
    }

    [UnityTest] public IEnumerator AllTwelveColorSkinsRenderCorrectRegionsWithoutChangingBodyGeometry()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.6f);
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var helpers=(Array)typeof(FirstLevelView).GetField("spineBaskets",Private).GetValue(view);
        var graphics=view.transform.Find("Safe Area/Layers/HUD").GetComponentsInChildren<SkeletonGraphic>();
        var apply=helpers.GetValue(0).GetType().GetMethod("ApplyColor");
        Assert.That(apply,Is.Not.Null,"Multicolor skin API must exist");
        var colors=new[]{"蓝","红","黄","紫"};
        for(var i=0;i<3;i++)
        {
            var g=graphics[i];g.freeze=true;g.AnimationState.ClearTracks();g.Skeleton.SetToSetupPose();g.Skeleton.UpdateWorldTransform();
            var bodyName=i==0?"ChatGPT 图像 2026年11月17日 20_44_26 拷贝 2":"ChatGPT 图像 2026年11月17日 20_44_33";
            var bodySlot=g.Skeleton.FindSlot(bodyName);
            float[] baseline=null;
            for(var c=0;c<4;c++)
            {
                apply.Invoke(helpers.GetValue(i),new object[]{c});g.Skeleton.UpdateWorldTransform();g.UpdateMesh();
                var body=(Spine.RegionAttachment)bodySlot.Attachment;var vertices=new float[8];body.ComputeWorldVertices(bodySlot.Bone,vertices,0);
                if(baseline==null)baseline=vertices;else for(var k=0;k<8;k++)Assert.That(vertices[k],Is.EqualTo(baseline[k]).Within(.001f),"Color must not move body geometry");
                var region=(Spine.AtlasRegion)body.RendererObject;
                var expected=i==2?new[]{"20_44_26","20_44_36","20_44_30","20_44_33"}[c]:null;
                if(i==2)Assert.That(region.name,Does.EndWith(expected),"Right export body mapping uses actual texture colors");
                else Assert.That(region.name,Does.StartWith(colors[c]+"/"));
                foreach(var slot in g.Skeleton.Slots)
                    if(slot.Data.Name=="图层 884"||(i==2&&(slot.Data.Name=="紫/图层 3"||slot.Data.Name.EndsWith("20_44_26")||slot.Data.Name.EndsWith("20_44_36")||slot.Data.Name.EndsWith("20_44_30"))))Assert.That(slot.Attachment,Is.Null);
                Assert.That(g.canvasRenderer.GetMesh().vertexCount,Is.GreaterThan(8));
            }
            g.freeze=false;
        }
    }

    [UnityTest] public IEnumerator ThreeAnimatedBasketsRenderInAllSevenScenesAndReplay()
    {
        for (var level = 1; level <= 7; level++)
        {
            yield return GameplayTestSupport.LoadLevel(level);
            yield return new WaitForSecondsRealtime(.6f);
            var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
            var hud = view.transform.Find("Safe Area/Layers/HUD");
            var graphics = hud.GetComponentsInChildren<SkeletonGraphic>();
            Assert.That(graphics.Length, Is.EqualTo(3));
            Assert.That(graphics.Select(g=>g.Skeleton.Skin.Name).Distinct().Count(),Is.EqualTo(3));
            for (var i = 0; i < 3; i++)
            {
                var graphic = graphics[i]; Assert.That(graphic.IsValid, Is.True);
                Assert.That(graphic.raycastTarget, Is.False);
                Assert.That(graphic.material.IsKeywordEnabled("_STRAIGHT_ALPHA_INPUT"), Is.True);
                Assert.That(hud.Find("Basket Arm " + (i + 1)).gameObject.activeSelf, Is.False);
                Assert.That(hud.Find("Order " + (i + 1)).GetComponent<Image>().color.a, Is.Zero);
                Assert.That(hud.Find("Order " + (i + 1)).GetComponent<Image>().canvasRenderer.cullTransparentMesh, Is.False);
                Assert.That(graphic.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(8));
                var worldBounds = graphic.canvasRenderer.GetMesh().bounds;
                var displayWidth = worldBounds.size.x * graphic.transform.localScale.x;
                Assert.That(displayWidth, Is.InRange(180f, 300f), "Canvas PPU must not magnify the basket over the entire board");
                graphic.freeze = true;
                foreach (var animation in new[] { "luo", "qi", "wupin" })
                {
                    graphic.Skeleton.SetToSetupPose();
                    graphic.AnimationState.SetAnimation(0, animation, false);
                    graphic.Update(.02f); graphic.UpdateMesh(); var first = graphic.canvasRenderer.GetMesh().vertices;
                    graphic.Update(.24f); graphic.UpdateMesh(); var second = graphic.canvasRenderer.GetMesh().vertices;
                    var moved = false;
                    for (var v = 0; v < Mathf.Min(first.Length, second.Length); v++) moved |= Vector3.Distance(first[v], second[v]) > .001f;
                    Assert.That(moved, Is.True, level + "/" + i + "/" + animation + " must move actual mesh vertices");
                    foreach (var slot in graphic.Skeleton.Slots)
                    {
                        if (slot.Data.Name == "图层 884" || (i == 2 && (slot.Data.Name == "紫/图层 3" || slot.Data.Name.EndsWith("20_44_26") || slot.Data.Name.EndsWith("20_44_36") || slot.Data.Name.EndsWith("20_44_30"))))
                            Assert.That(slot.Attachment, Is.Null, "Reference/background layer must stay filtered during animation");
                    }
                }
            }
            // Exercise the existing pickup-arrival hook, including completion and replacement queue.
            var model = ClutterHuntApp.Interface.GetModel<LevelModel>();
            var order = model.OrderAt(0);
            var land = typeof(FirstLevelView).GetMethod("FinishPickupFlight", Private);
            var ghost = new GameObject("Test pickup", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            land.Invoke(view, new object[] { new Pickup(PickupStatus.Order, 0, 0, order), ghost });
            Assert.That(graphics[0].AnimationState.GetCurrent(0).Animation.Name, Is.EqualTo("wupin"));
            var completed = new LevelOrder();
            ghost = new GameObject("Completed pickup", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            land.Invoke(view, new object[] { new Pickup(PickupStatus.Order, 0, 0, completed), ghost });
            Assert.That(graphics[0].AnimationState.GetCurrent(0).Animation.Name, Is.EqualTo("qi"));
            Assert.That(graphics[0].AnimationState.GetCurrent(0).Next.Animation.Name, Is.EqualTo("luo"));
            typeof(FirstLevelView).GetMethod("Restart", Private).Invoke(view, null);
            foreach (var graphic in graphics)
            {
                Assert.That(graphic.AnimationState.GetCurrent(0).Animation.Name, Is.EqualTo("luo"));
                Assert.That(graphic.AnimationState.GetCurrent(0).TrackTime, Is.LessThan(.1f));
                graphic.freeze = false;
            }
            while (ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value < 5)
                ClutterHuntApp.Interface.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));
        }
    }

    [UnityTest] public IEnumerator MissingOrInvalidTemplateLeavesStaticHudUsable()
    {
        yield return GameplayTestSupport.LoadLevel(1); yield return null;
        var method = typeof(FirstLevelView).Assembly.GetType("ClutterHunt.SpineOrderBasket").GetMethod("TryMount", BindingFlags.Public | BindingFlags.Static);
        var parent = new GameObject("Fallback basket", typeof(RectTransform), typeof(Image));
        var invalid = new GameObject("Invalid template", typeof(RectTransform), typeof(SkeletonGraphic));
        try
        {
            Assert.That(method.Invoke(null, new object[] { null, parent.transform, 0 }), Is.Null);
            Assert.That(method.Invoke(null, new object[] { invalid.GetComponent<SkeletonGraphic>(), parent.transform, 0 }), Is.Null);
            Assert.That(parent.transform.childCount, Is.Zero);
            Assert.That(parent.GetComponent<Image>().color.a, Is.EqualTo(1f));
        }
        finally { UnityEngine.Object.Destroy(parent); UnityEngine.Object.Destroy(invalid); }
    }

    [UnityTest] public IEnumerator CaptureBothPortraitsAndAnimationFrames()
    {
#if UNITY_EDITOR
        var asm = typeof(UnityEditor.Editor).Assembly; var type = asm.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance").GetValue(null, null);
        var group = type.GetProperty("currentGroup").GetValue(sizes, null); var gameType = asm.GetType("UnityEditor.GameView");
        var window = UnityEditor.EditorWindow.GetWindow(gameType); var original = (int)gameType.GetProperty("selectedSizeIndex").GetValue(window, null);
        const string folder = "/private/tmp/clutter-spine38"; Directory.CreateDirectory(folder);
        foreach (var vp in new[] { new Vector2Int(720, 1560), new Vector2Int(1080, 1920) })
        {
            var size = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"), Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), vp.x, vp.y, "Spine baskets");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window, index, null); window.Repaint();
            try
            {
                yield return GameplayTestSupport.LoadLevel(1); yield return new WaitForSecondsRealtime(.7f);
                ScreenCapture.CaptureScreenshot(folder + "/Level1-" + vp.x + "x" + vp.y + ".png"); for (var f = 0; f < 12; f++) yield return null;
                var graphics = UnityEngine.Object.FindObjectsOfType<SkeletonGraphic>();
                foreach (var graphic in graphics) { graphic.freeze = true; graphic.Skeleton.SetToSetupPose(); graphic.AnimationState.SetAnimation(0, "wupin", false); graphic.Update(0); }
                for (var frame = 0; frame < 6; frame++)
                {
                    foreach (var graphic in graphics) { graphic.Update(.08f); graphic.UpdateMesh(); }
                    ScreenCapture.CaptureScreenshot(folder + "/Receive-" + vp.x + "-" + frame + ".png"); for (var f = 0; f < 3; f++) yield return null;
                }
            }
            finally { gameType.GetProperty("selectedSizeIndex").SetValue(window, original, null); group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index }); }
        }
#endif
    }
}
