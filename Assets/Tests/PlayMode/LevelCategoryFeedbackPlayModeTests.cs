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
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class LevelCategoryFeedbackPlayModeTests
{
    private object previous;
    private Action<ClutterHuntApp> patch;
    private Scene loaded;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous = App.GetValue(null); patch = ClutterHuntApp.OnRegisterPatch; App.SetValue(null, null);
        ClutterHuntApp.OnRegisterPatch = a => a.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        Time.timeScale = 1;
        if (loaded.IsValid() && loaded.isLoaded)
        {
            var cleanup = SceneManager.CreateScene("CategoryFeedbackCleanup"); SceneManager.SetActiveScene(cleanup);
            yield return SceneManager.UnloadSceneAsync(loaded);
        }
        App.SetValue(null, previous); ClutterHuntApp.OnRegisterPatch = patch;
    }
    private IEnumerator Load(string name = "Level06")
    {
        yield return GameplayTestSupport.LoadLevel(LevelCatalog.Number(name)); loaded = SceneManager.GetActiveScene();
        yield return new WaitForSecondsRealtime(.78f);
    }
    private static FirstLevelView View => UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model => ClutterHuntApp.Interface.GetModel<LevelModel>();
    private static Transform Toast(FirstLevelView view) => view.transform.Find("Safe Area/Layers/Toasts/Level Category Toast");
    private static void Invoke(FirstLevelView view, string method, params object[] args) => typeof(FirstLevelView).GetMethod(method, Private).Invoke(view, args);
    private static void AssertNavyMikado(Text text)
    {
        Assert.That(text.font.name, Is.EqualTo("MikadoBlack"));
        Assert.That((Color32)text.color, Is.EqualTo(new Color32(18, 59, 120, 255)));
        Assert.That(text.text.Any(c => c >= 0x3400 && c <= 0x9fff), Is.False, text.text);
    }
    // A real EventSystem click through Board Input, selected from visible uncovered source geometry.
    private static int ClickItem(FirstLevelView view, bool stash, int differentCategory = -1)
    {
        var model = Model; var definition = model.Definition;
        var geometry = typeof(LevelSystem).GetField("board", Private).GetValue(ClutterHuntApp.Interface.GetSystem<LevelSystem>());
        var remaining = typeof(LevelModel).GetProperty("RemainingItems", Private).GetValue(model, null);
        var board = (RectTransform)typeof(FirstLevelView).GetField("board", Private).GetValue(view);
        var orders = Enumerable.Range(0, model.OrderSlotCount).Select(i => model.OrderAt(i)?.category ?? -1).ToArray();
        for (var item = definition.placements.Length - 1; item >= 0; item--)
        {
            if (!model.HasItem(item)) continue;
            var p = definition.placements[item]; var category = definition.shapes[p.shape].category;
            if (orders.Contains(category) == stash || category == differentCategory) continue;
            if ((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry, new object[] { item, remaining })) continue;
            var screen = RectTransformUtility.WorldToScreenPoint(null, board.TransformPoint(p.position));
            if (screen.x < 4 || screen.x > Screen.width - 4 || screen.y < 4 || screen.y > Screen.height - 4) continue;
            if (!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard", Private).Invoke(view, new object[] { screen, null })) continue;
            if ((int)geometry.GetType().GetMethod("Hit").Invoke(geometry, new object[] { p.position, remaining }) != item) continue;
            var data = new PointerEventData(EventSystem.current) { position = screen, pressPosition = screen, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0 || hits[0].gameObject.name != "Board Input") continue;
            Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler), Is.EqualTo(view.gameObject));
            Assert.That(model.HasItem(item), Is.False, "Real click must collect this fixture item.");
            return item;
        }
        Assert.Fail("Fixture needs an uncovered visible " + (stash ? "stash" : "order") + " item."); return -1;
    }
    [UnityTest] public IEnumerator CoveredItemShakesWithoutCollectionAndRestoresAfterRepeatDisableAndReplay()
    {
        yield return Load();var view=View;var model=Model;
        var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(ClutterHuntApp.Interface.GetSystem<LevelSystem>());
        var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(model,null);
        var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);
        var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(view);
        var items=(Image[])typeof(FirstLevelView).GetField("boardItems",Private).GetValue(view);
        var selected=-1;var screen=Vector2.zero;
        for(var i=0;i<bounds.Length&&selected<0;i++)
        {
            if(!(bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{i,remaining}))continue;
            for(var y=1;y<8&&selected<0;y++)for(var x=1;x<8&&selected<0;x++)
            {
                var point=bounds[i].min+Vector2.Scale(bounds[i].size,new Vector2(x/8f,y/8f));
                if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{point,remaining})!=i)continue;
                var candidate=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(point));
                if(candidate.x<4||candidate.x>Screen.width-4||candidate.y<4||candidate.y>Screen.height-4)continue;
                if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(view,new object[]{candidate,null}))continue;
                selected=i;screen=candidate;
            }
        }
        Assert.That(selected,Is.GreaterThanOrEqualTo(0),"Need a visible portion of a covered fixture item.");
        Action click=()=>{
            var data=new PointerEventData(EventSystem.current){position=screen,pressPosition=screen,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
            Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(view.gameObject));
        };
        var target=items[selected].rectTransform;var origin=target.anchoredPosition;
        var count=model.RemainingCount;var stash=model.Stash.Count;var collected=Enumerable.Range(0,model.OrderSlotCount).Select(model.CollectedAt).ToArray();
        Time.timeScale=0;click();var elapsed=0f;var movement=0f;
        while(elapsed<.12f){yield return null;elapsed+=Time.unscaledDeltaTime;movement=Mathf.Max(movement,Vector2.Distance(target.anchoredPosition,origin));}
        Assert.That(movement,Is.GreaterThan(.5f),"Blocked click needs visible shake feedback.");
        click();yield return new WaitForSecondsRealtime(.35f);Assert.That(target.anchoredPosition,Is.EqualTo(origin));
        Assert.That(model.RemainingCount,Is.EqualTo(count));Assert.That(model.Stash.Count,Is.EqualTo(stash));Assert.That(model.HasItem(selected),Is.True);
        Assert.That(Enumerable.Range(0,model.OrderSlotCount).Select(model.CollectedAt),Is.EqualTo(collected));
        Assert.That((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view),Is.False);
        click();yield return null;view.enabled=false;Assert.That(target.anchoredPosition,Is.EqualTo(origin));view.enabled=true;
        click();yield return null;Invoke(view,"Restart");Assert.That(target.anchoredPosition,Is.EqualTo(origin));
        yield return new WaitForSecondsRealtime(.3f);Assert.That(target.anchoredPosition,Is.EqualTo(origin));
    }
    private static Transform ActiveIdleHalo()=>View.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t=>t.name=="Idle Collection Hint"&&t.gameObject.activeInHierarchy);
    private static void SetIdleElapsed(float value)
    {
        var field=typeof(FirstLevelView).GetField("idleHintElapsed",Private);Assert.That(field,Is.Not.Null,"Idle hint clock is missing.");field.SetValue(View,value);
    }
    [UnityTest] public IEnumerator IdleHintAppearsAfterFifteenActiveSecondsAndRealItemClickResetsIt()
    {
        yield return Load("Level04");Time.timeScale=0;var view=View;var items=(Image[])typeof(FirstLevelView).GetField("boardItems",Private).GetValue(view);
        var positions=items.Select(i=>i.rectTransform.anchoredPosition).ToArray();var scales=items.Select(i=>i.rectTransform.localScale).ToArray();var count=Model.RemainingCount;
        SetIdleElapsed(14);yield return new WaitForSecondsRealtime(.15f);Assert.That(ActiveIdleHalo(),Is.Null);
        SetIdleElapsed(14.95f);yield return new WaitForSecondsRealtime(.18f);var halo=ActiveIdleHalo();Assert.That(halo,Is.Not.Null);
        Assert.That(halo.GetComponent<Graphic>().raycastTarget,Is.False);var item=Array.FindIndex(items,i=>i.transform==halo.parent);Assert.That(item,Is.GreaterThanOrEqualTo(0));
        var category=Model.Definition.shapes[Model.Definition.placements[item].shape].category;Assert.That(Enumerable.Range(0,Model.OrderSlotCount).Any(slot=>Model.OrderAt(slot)?.category==category),Is.True);
        var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(ClutterHuntApp.Interface.GetSystem<LevelSystem>());var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(Model,null);
        Assert.That((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{item,remaining}),Is.False);
        Assert.That(items.Select(i=>i.rectTransform.anchoredPosition),Is.EqualTo(positions));Assert.That(items.Select(i=>i.rectTransform.localScale),Is.EqualTo(scales));Assert.That(Model.RemainingCount,Is.EqualTo(count));
        var id=halo.GetInstanceID();System.IO.Directory.CreateDirectory("/private/tmp/idle-collection-hint");ScreenCapture.CaptureScreenshot("/private/tmp/idle-collection-hint/hint.png");for(var f=0;f<10;f++)yield return null;
        ClickItem(view,false);Assert.That(ActiveIdleHalo(),Is.Null);yield return new WaitForSecondsRealtime(.7f);
        SetIdleElapsed(15);yield return new WaitForSecondsRealtime(.1f);Assert.That(ActiveIdleHalo(),Is.Not.Null);Assert.That(ActiveIdleHalo().GetInstanceID(),Is.EqualTo(id));
        view.enabled=false;Assert.That(ActiveIdleHalo(),Is.Null);view.enabled=true;yield return new WaitForSecondsRealtime(.1f);Assert.That(ActiveIdleHalo(),Is.Null);
    }
    [UnityTest] public IEnumerator IdleHintWaitsThroughModalsAndPauseAndNeverAppearsAfterWin()
    {
        yield return Load("Level04");var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();SetIdleElapsed(14.5f);menu.SettingsOpen.Value=true;
        yield return new WaitForSecondsRealtime(.3f);Assert.That((float)typeof(FirstLevelView).GetField("idleHintElapsed",Private).GetValue(View),Is.EqualTo(14.5f).Within(.05));Assert.That(ActiveIdleHalo(),Is.Null);
        menu.SettingsOpen.Value=false;Invoke(View,"OnApplicationPause",true);yield return new WaitForSecondsRealtime(.3f);Assert.That(ActiveIdleHalo(),Is.Null);
        Invoke(View,"OnApplicationPause",false);SetIdleElapsed(15);yield return new WaitForSecondsRealtime(.1f);Assert.That(ActiveIdleHalo(),Is.Not.Null);
        typeof(LevelModel).GetProperty("Status").SetValue(Model,LevelStatus.Won);yield return null;Assert.That(ActiveIdleHalo(),Is.Null);
    }
    private static string ItemEnglish(int item)
    {
        var d = Model.Definition; var c = d.shapes[d.placements[item].shape].category;
        var label = d.orders.First(o => o.category == c).label;
        return (string)typeof(FirstLevelView).Assembly.GetType("ClutterHunt.LevelCategoryNames").GetMethod("English").Invoke(null, new object[] { label });
    }
    [UnityTest] public IEnumerator EveryLevelUsesEnglishNavyMikadoAndLongNamesStayInsideTheHeader()
    {
        var asm = typeof(UnityEditor.Editor).Assembly; var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null, null);
        var group = sizesType.GetProperty("currentGroup").GetValue(sizes, null); var gt = asm.GetType("UnityEditor.GameView");
        var window = UnityEditor.EditorWindow.GetWindow(gt); var original = (int)gt.GetProperty("selectedSizeIndex").GetValue(window, null);
        foreach (var viewport in new[] { new Vector2Int(720, 1560), new Vector2Int(1080, 1920) })
        {
            var size = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"), Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), viewport.x, viewport.y, "English category verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gt.GetProperty("selectedSizeIndex").SetValue(window, index, null); window.Repaint();
            try
            {
        for (var level = 1; level <= 7; level++)
        {
            yield return Load("Level" + level.ToString("00"));
            Assert.That(Toast(View), Is.Null, "Do not preload feedback at startup.");
            var labels = (Text[])typeof(FirstLevelView).GetField("orderLabels", Private).GetValue(View);
            foreach (var text in labels)
            {
                AssertNavyMikado(text);
                var count = (RectTransform)text.transform.parent.Find("Count Badge");
                Assert.That(text.rectTransform.anchoredPosition.y + text.rectTransform.rect.yMax, Is.LessThanOrEqualTo(-6f), "Category must be below the yellow rim.");
                Assert.That(text.rectTransform.anchoredPosition.y + text.rectTransform.rect.yMin, Is.GreaterThan(count.anchoredPosition.y + count.rect.yMax), "Category must stay above the numeric badge.");
                foreach (var name in new[] { "Skirts & Shorts", "Crumpled Paper", "Water Bottles", "Toy Vehicles", "Shopping Bags" })
                {
                    text.text = name; Canvas.ForceUpdateCanvases(); yield return null;
                    Assert.That(text.cachedTextGenerator.vertexCount, Is.GreaterThan(4));
                    Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(name.Length), "No category may be truncated.");
                    // Mikado has a one-pixel glyph overhang beyond its advance; preserve the basket's ten-unit inset.
                    var inkBounds = text.rectTransform.rect; inkBounds.xMin -= 2f; inkBounds.xMax += 2f;
                    foreach (var vertex in text.cachedTextGenerator.verts.Take(text.cachedTextGenerator.vertexCount - 4))
                        Assert.That(inkBounds.Contains((Vector2)vertex.position / text.pixelsPerUnit), Is.True, name + " must fit inside the category header. vertex=" + vertex.position + " ppu=" + text.pixelsPerUnit + " rect=" + text.rectTransform.rect + " usedFont=" + text.cachedTextGenerator.fontSizeUsedForBestFit);
                }
            }
            if (level == 3)
            {
                ClickItem(View, true); yield return new WaitForSecondsRealtime(.72f);
                var tag = Toast(View); var component = tag.GetComponents<MonoBehaviour>().First(c => c.GetType().Name == "LevelCategoryToastView");
                var show = component.GetType().GetMethod("Show", new[] { typeof(string), typeof(RectTransform) });
                Assert.That(show, Is.Not.Null, "Category tag must follow the incoming item.");
                var tray = (RectTransform)typeof(FirstLevelView).GetField("storageTray", Private).GetValue(View);
                foreach (var slot in new[] { 1, 4, 7 })
                foreach (var name in new[] { "Skirts & Shorts", "Crumpled Paper", "Water Bottles", "Toy Vehicles", "Shopping Bags" })
                {
                    var icon = (RectTransform)tray.Find("Slot " + slot + "/Stored Item");
                    show.Invoke(component, new object[] { name, icon }); Canvas.ForceUpdateCanvases(); yield return null;
                    var tagRect = (RectTransform)tag; var corners = new Vector3[4]; tagRect.GetWorldCorners(corners);
                    Assert.That(Mathf.Abs(tagRect.TransformPoint(tagRect.rect.center).x - icon.TransformPoint(icon.rect.center).x), Is.LessThan(.2f), "The tag center must be directly over this item.");
                    Assert.That(corners[0].x, Is.GreaterThanOrEqualTo(0f)); Assert.That(corners[2].x, Is.LessThanOrEqualTo((float)Screen.width));
                    Assert.That(tag.GetComponentInChildren<Text>().cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(name.Length), name + " must remain fully readable even in edge slots. root=" + tagRect.rect + " text=" + tag.GetComponentInChildren<Text>().rectTransform.rect + " usedFont=" + tag.GetComponentInChildren<Text>().cachedTextGenerator.fontSizeUsedForBestFit + " pref=" + tag.GetComponentInChildren<Text>().preferredWidth + " ppu=" + tag.GetComponentInChildren<Text>().pixelsPerUnit);
                }
            }
        }
            }
            finally { gt.GetProperty("selectedSizeIndex").SetValue(window, original, null); group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index }); }
        }
    }
    [UnityTest] public IEnumerator RealLandingsShowLatestCategoryForTwoUnscaledSecondsWithoutBlockingInput()
    {
        yield return Load(); var view = View;
        var first = ClickItem(view, true);
        Assert.That(Toast(view), Is.Null, "Wait for landing, not the initial tap.");
        yield return new WaitForSecondsRealtime(.72f);
        var toast = Toast(view); Assert.That(toast, Is.Not.Null, "A stash landing must show category feedback.");
        var instance = toast.GetInstanceID(); var text = toast.GetComponentInChildren<Text>(); Assert.That(text.text, Is.EqualTo(ItemEnglish(first))); AssertNavyMikado(text);
        Assert.That(toast.GetComponentsInChildren<Canvas>(true), Is.Empty);
        Assert.That(toast.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);
        Assert.That(toast.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        var tray = (RectTransform)typeof(FirstLevelView).GetField("storageTray", Private).GetValue(view);
        var frame = (RectTransform)toast;
        Assert.That(frame.rect.width, Is.LessThanOrEqualTo(tray.rect.width * .4f), "Use a small category tag, not a wide banner.");
        var corners = new Vector3[4]; var trayCorners = new Vector3[4]; frame.GetWorldCorners(corners); tray.GetWorldCorners(trayCorners);
        var firstIcon = (RectTransform)tray.Find("Slot 1/Stored Item");
        Assert.That(Mathf.Abs(frame.TransformPoint(frame.rect.center).x - firstIcon.TransformPoint(firstIcon.rect.center).x), Is.LessThan(.2f), "Tag must be directly over the incoming item.");
        Assert.That(corners[0].y, Is.GreaterThan(trayCorners[1].y), "The full label frame must sit above the tray.");
        yield return new WaitForSecondsRealtime(.8f);
        var category = Model.Definition.shapes[Model.Definition.placements[first].shape].category;
        var second = ClickItem(view, true, category);
        yield return new WaitForSecondsRealtime(.72f);
        Assert.That(Toast(view).GetInstanceID(), Is.EqualTo(instance)); Assert.That(text.text, Is.EqualTo(ItemEnglish(second)));
        Time.timeScale = 0;
        yield return new WaitForSecondsRealtime(.75f); Assert.That(toast.gameObject.activeSelf, Is.True, "A new landing resets the deadline.");
        yield return new WaitForSecondsRealtime(1.35f); Assert.That(toast.gameObject.activeSelf, Is.False, "Hide after two real seconds even at timeScale zero.");
        Time.timeScale = 1;
        ClickItem(view, false); yield return new WaitForSecondsRealtime(.95f);
        Assert.That(toast.gameObject.activeSelf, Is.False, "Order pickups must not show stash feedback.");
        ClickItem(view, true); yield return new WaitForSecondsRealtime(.72f);
        Assert.That(toast.gameObject.activeSelf, Is.True);
        view.enabled = false; yield return null; Assert.That(toast.gameObject.activeSelf, Is.False);
        view.enabled = true; yield return null; Assert.That(toast.gameObject.activeSelf, Is.False, "Re-enable must not resurrect an old caption.");
        ClickItem(view, true); yield return new WaitForSecondsRealtime(.72f);
        Invoke(view, "Restart"); yield return null; Assert.That(toast.gameObject.activeSelf, Is.False, "Replay clears transient feedback.");
    }
    [UnityTest] public IEnumerator DisablingDuringFlightCannotOpenAStaleCategoryTag()
    {
        yield return Load(); var view = View; ClickItem(view, true); view.enabled = false;
        yield return new WaitForSecondsRealtime(.05f); view.enabled = true;
        yield return new WaitForSecondsRealtime(.75f);
        Assert.That(Toast(view) == null || !Toast(view).gameObject.activeSelf, Is.True, "Disabling then re-enabling during flight must not reopen old feedback.");
    }
    [UnityTest] public IEnumerator MissingToastHasReadableNonblockingFallbackAndDoesNotInterruptFullTrayFailure()
    {
        yield return Load(); var view = View;
        var resource = typeof(FirstLevelView).GetField("categoryToastResource", Private);
        Assert.That(resource, Is.Not.Null, "Keep the first-use toast key configurable."); resource.SetValue(view, "MissingCategoryToast");
        LogAssert.Expect(LogType.Warning, "Missing or invalid category toast: MissingCategoryToast");
        var item = ClickItem(view, true); yield return new WaitForSecondsRealtime(.72f);
        var toast = Toast(view); Assert.That(toast, Is.Not.Null); Assert.That(toast.GetComponentInChildren<Text>().text, Is.EqualTo(ItemEnglish(item)));
        AssertNavyMikado(toast.GetComponentInChildren<Text>());
        var model = Model; var final = -1;
        for (var i = 0; i < 6; i++) { final = ClickItem(view, true); yield return new WaitForSecondsRealtime(.72f); }
        Assert.That(model.Stash.Count, Is.EqualTo(7), "Reach failure through actual pointer pickups.");
        Assert.That(toast.gameObject.activeSelf, Is.True); Assert.That(toast.GetComponentInChildren<Text>().text, Is.EqualTo(ItemEnglish(final)));
        Assert.That(view.transform.Find("Safe Area/Layers/Popups/Storage Full Failure Popup").gameObject.activeSelf, Is.True);
        Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
        yield return new WaitForSecondsRealtime(2f); Assert.That(toast.gameObject.activeSelf, Is.False);
    }
}
#endif
