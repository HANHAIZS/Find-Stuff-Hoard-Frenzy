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

public sealed class StorageFullRevivePlayModeTests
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
        var scene = SceneManager.GetActiveScene(); var cleanup = SceneManager.CreateScene("StorageReviveCleanup");
        SceneManager.SetActiveScene(cleanup); if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        App.SetValue(null, previous); ClutterHuntApp.OnRegisterPatch = patch;
    }
    private static void Click(Transform target)
    {
        Assert.That(target, Is.Not.Null); Canvas.ForceUpdateCanvases(); var rect = (RectTransform)target;
        var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)), button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits); Assert.That(hits, Is.Not.Empty, target.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler), Is.EqualTo(target.gameObject), target.name);
    }
    private static int[] Fail(FirstLevelView view)
    {
        var model = ClutterHuntApp.Interface.GetModel<LevelModel>();
        var categories = Enumerable.Range(0, model.OrderSlotCount).Select(i => model.OrderAt(i)?.category ?? -1).ToArray();
        var ids = Enumerable.Range(0, model.Definition.placements.Length).Where(i => model.HasItem(i) && !categories.Contains(model.Definition.shapes[model.Definition.placements[i].shape].category)).Take(7).ToArray();
        Assert.That(ids, Has.Length.EqualTo(7), "Fixture needs seven non-order item IDs.");
        var stash = (List<int>)typeof(LevelModel).GetProperty("MutableStash", Private).GetValue(model, null);
        foreach (var id in ids) { typeof(LevelModel).GetMethod("RemoveItem", Private).Invoke(model, new object[] { id }); stash.Add(id); }
        typeof(LevelModel).GetProperty("Status").SetValue(model, LevelStatus.Failed);
        typeof(FirstLevelView).GetMethod("FinishPickup", Private).Invoke(view, new object[] { new Pickup(PickupStatus.Stash, ids[6], 6) });
        return ids;
    }
    private static Transform Popup(FirstLevelView view) => view.transform.Find("Safe Area/Layers/Popups/Storage Full Failure Popup");
    [UnityTest] public IEnumerator ClearButtonRestoresOriginalItemsContinuesAndReusesThePopup()
    {
        yield return SceneManager.LoadSceneAsync("Level03"); for (var i = 0; i < 12; i++) yield return null;
        var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Assert.That(Popup(view), Is.Null, "Popup must load on first failure, not startup.");
        var app = ClutterHuntApp.Interface; var model = app.GetModel<LevelModel>(); var wallet = app.GetModel<WalletModel>();
        wallet.Coins.Value = 3000; var energy = wallet.Energy.Value;
        var board = (RectTransform)typeof(FirstLevelView).GetField("board", Private).GetValue(view);
        var portrait = typeof(FirstLevelView).GetField("portraitScale", Private).GetValue(view);
        portrait.GetType().GetMethod("PanTo", Private).Invoke(portrait, new object[] { -120f }); var pan = board.anchoredPosition;
        var images = (Image[])typeof(FirstLevelView).GetField("boardItems", Private).GetValue(view);
        var positions = images.Select(i => i.rectTransform.anchoredPosition).ToArray();
        var scales = images.Select(i => i.rectTransform.localScale).ToArray(); var rotations = images.Select(i => i.rectTransform.localRotation).ToArray();
        var ids = Fail(view); yield return new WaitForSecondsRealtime(.3f);
        var popup = Popup(view); Assert.That(popup, Is.Not.Null, "Full storage must show the imported failure popup.");
        Assert.That(popup.GetComponentsInChildren<Canvas>(true), Is.Empty);
        Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        var instance = popup.GetInstanceID(); var count = model.RemainingCount; var orders = Enumerable.Range(0, 3).Select(i => model.OrderAt(i)).ToArray();
        Click(popup.Find("PopupContent/Clear"));
        Assert.That(model.Status, Is.EqualTo(LevelStatus.Playing)); Assert.That(wallet.Coins.Value, Is.EqualTo(2100));
        Assert.That(model.Stash, Is.EqualTo(ids.Skip(3))); Assert.That(model.RemainingCount, Is.EqualTo(count + 3));
        for (var i = 0; i < 3; i++) { Assert.That(images[ids[i]].gameObject.activeSelf, Is.True); Assert.That(images[ids[i]].rectTransform.anchoredPosition, Is.EqualTo(positions[ids[i]])); Assert.That(images[ids[i]].rectTransform.localScale, Is.EqualTo(scales[ids[i]])); Assert.That(images[ids[i]].rectTransform.localRotation, Is.EqualTo(rotations[ids[i]])); Assert.That(model.OrderAt(i), Is.SameAs(orders[i])); }
        popup.Find("PopupContent/Clear").GetComponent<Button>().onClick.Invoke(); Assert.That(wallet.Coins.Value, Is.EqualTo(2100), "A stale double click must not charge.");
        yield return new WaitForSecondsRealtime(.2f); yield return null;
        Assert.That(popup.gameObject.activeSelf, Is.False); Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts, Is.True);
        Assert.That(board.anchoredPosition, Is.EqualTo(pan)); Assert.That(wallet.Energy.Value, Is.EqualTo(energy));
        var stash = (List<int>)typeof(LevelModel).GetProperty("MutableStash", Private).GetValue(model, null);
        foreach (var id in ids.Take(3)) { typeof(LevelModel).GetMethod("RemoveItem", Private).Invoke(model, new object[] { id }); stash.Add(id); }
        typeof(LevelModel).GetProperty("Status").SetValue(model, LevelStatus.Failed);
        typeof(FirstLevelView).GetMethod("FinishPickup", Private).Invoke(view, new object[] { new Pickup(PickupStatus.Stash, ids[2], 6) });
        yield return new WaitForSecondsRealtime(.3f); Assert.That(Popup(view).GetInstanceID(), Is.EqualTo(instance));
        view.enabled = false; yield return null;
        Assert.That(popup.gameObject.activeSelf, Is.False); Assert.That(app.GetUtility<GameFoundation.UI.UiPopupRouter>().ActiveView, Is.Null);
        view.enabled = true; yield return new WaitForSecondsRealtime(.3f);
        Assert.That(popup.gameObject.activeSelf, Is.True, "Re-enable must restore the unresolved failure and its action buttons.");
        Assert.That(Popup(view).GetInstanceID(), Is.EqualTo(instance));
        Click(popup.Find("PopupContent/Clear")); yield return new WaitForSecondsRealtime(.2f); yield return null;
        Assert.That(model.Status, Is.EqualTo(LevelStatus.Playing)); Assert.That(wallet.Coins.Value, Is.EqualTo(1200));

    }
    [UnityTest] public IEnumerator InsufficientBalanceOpensShopWithoutSpendingOrReviving()
    {
        yield return SceneManager.LoadSceneAsync("Level03"); for (var i = 0; i < 12; i++) yield return null;
        var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>(); var app = ClutterHuntApp.Interface;
        var model = app.GetModel<LevelModel>(); var wallet = app.GetModel<WalletModel>(); wallet.Coins.Value = 899;
        var ids = Fail(view); yield return new WaitForSecondsRealtime(.3f); var popup = Popup(view);
        Assert.That(popup, Is.Not.Null, "Full storage must show the imported failure popup.");
        var energy = wallet.Energy.Value; var definition = model.Definition;
        Click(popup.Find("PopupContent/Clear"));
        for (var i = 0; i < 300 && SceneManager.GetActiveScene().name != "MainMenu"; i++) yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu")); Assert.That(app.GetModel<MenuModel>().Selected.Value, Is.EqualTo(MenuTab.Shop)); Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
        Assert.That(model.Definition, Is.SameAs(definition)); Assert.That(wallet.Coins.Value, Is.EqualTo(899)); Assert.That(wallet.Energy.Value, Is.EqualTo(energy));
    }
    [UnityTest] public IEnumerator CloseReturnsHomeKeepingTheFailureAndCoins()
    {
        yield return SceneManager.LoadSceneAsync("Level03"); for (var i = 0; i < 12; i++) yield return null;
        var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>(); var app = ClutterHuntApp.Interface;
        var model = app.GetModel<LevelModel>(); var wallet = app.GetModel<WalletModel>(); wallet.Coins.Value = 899;
        Fail(view); yield return new WaitForSecondsRealtime(.3f); var popup = Popup(view);
        Assert.That(popup, Is.Not.Null, "Full storage must show the imported failure popup.");
        Click(popup.Find("PopupContent/Close"));
        for (var i = 0; i < 300 && SceneManager.GetActiveScene().name != "MainMenu"; i++) yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu")); Assert.That(app.GetModel<MenuModel>().Selected.Value, Is.EqualTo(MenuTab.Home));
        Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed)); Assert.That(wallet.Coins.Value, Is.EqualTo(899));
    }

    [UnityTest] public IEnumerator MissingPrefabFallbackCanRecoverWithoutLeavingGameplayBlocked()
    {
        yield return SceneManager.LoadSceneAsync("Level03"); for (var i = 0; i < 12; i++) yield return null;
        var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var field = typeof(FirstLevelView).GetField("storageFullFailureResource", Private);
        Assert.That(field, Is.Not.Null); field.SetValue(view, "MissingStorageFullPopup");
        LogAssert.Expect(LogType.Warning, "Missing or invalid storage-full popup: MissingStorageFullPopup");
        Fail(view); yield return null;
        Assert.That(view.transform.Find("Safe Area/Layers/Popups/Result Modal").gameObject.activeSelf, Is.True);
        Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value, Is.EqualTo(1600));
        field.SetValue(view, "Prefabs/UI/Popups/StorageFullFailurePopup");
        typeof(FirstLevelView).GetMethod("ShowResult", Private).Invoke(view, null);
        yield return new WaitForSecondsRealtime(.3f);
        Click(Popup(view).Find("PopupContent/Clear")); yield return new WaitForSecondsRealtime(.2f); yield return null;
        Assert.That(ClutterHuntApp.Interface.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Playing));
        Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts, Is.True, "Retire the fallback modal when the real resource recovers.");
    }
    [UnityTest] public IEnumerator PortraitHotspotsFitAndLoadingCannotInvokeStaleActions()
    {
        var asm = typeof(UnityEditor.Editor).Assembly; var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null, null);
        var group = sizesType.GetProperty("currentGroup").GetValue(sizes, null); var gameType = asm.GetType("UnityEditor.GameView");
        var window = UnityEditor.EditorWindow.GetWindow(gameType); var original = (int)gameType.GetProperty("selectedSizeIndex").GetValue(window, null);
        foreach (var viewport in new[] { new Vector2Int(720, 1560), new Vector2Int(1080, 1920) })
        {
            var size = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"), Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), viewport.x, viewport.y, "Storage-full verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size }); var index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window, index, null); window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("Level03"); for (var i = 0; i < 12; i++) yield return null;
                var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>(); Fail(view); yield return new WaitForSecondsRealtime(.3f); Canvas.ForceUpdateCanvases();
                var popup = Popup(view); Assert.That(popup, Is.Not.Null);
                foreach (var control in new[] { popup.Find("PopupContent"), popup.Find("PopupContent/Clear"), popup.Find("PopupContent/Close") })
                {
                    var corners = new Vector3[4]; ((RectTransform)control).GetWorldCorners(corners);
                    foreach (var corner in corners) { var pt = RectTransformUtility.WorldToScreenPoint(null, corner); Assert.That(pt.x, Is.InRange(-1f, viewport.x + 1f), control.name); Assert.That(pt.y, Is.InRange(-1f, viewport.y + 1f), control.name); }
                }
                var data = new PointerEventData(EventSystem.current) { position = new Vector2(12, 12) }; var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
                Assert.That(hits, Is.Not.Empty); Assert.That(hits[0].gameObject, Is.SameAs(popup.Find("DimBackground").gameObject));
                var app = ClutterHuntApp.Interface; var wallet = app.GetModel<WalletModel>(); var coins = wallet.Coins.Value; var menu = app.GetModel<MenuModel>();
                menu.Loading.Value = true; popup.Find("PopupContent/Clear").GetComponent<Button>().onClick.Invoke(); popup.Find("PopupContent/Close").GetComponent<Button>().onClick.Invoke();
                Assert.That(wallet.Coins.Value, Is.EqualTo(coins)); Assert.That(app.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Failed)); Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level03")); menu.Loading.Value = false;
                System.IO.Directory.CreateDirectory("/private/tmp/storage-full-revive/captures"); var file = "/private/tmp/storage-full-revive/captures/StorageFull-" + viewport.x + "x" + viewport.y + "-" + Guid.NewGuid().ToString("N") + ".png";
                ScreenCapture.CaptureScreenshot(file); for (var i = 0; i < 120 && !System.IO.File.Exists(file); i++) yield return null; Assert.That(System.IO.File.Exists(file), Is.True);
            }
            finally { gameType.GetProperty("selectedSizeIndex").SetValue(window, original, null); group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { index }); }
        }
    }

    [UnityTest] public IEnumerator CoinNotificationCannotReenterPurchaseOrNavigateAway()
    {
        yield return SceneManager.LoadSceneAsync("Level03"); for (var i = 0; i < 12; i++) yield return null;
        var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>(); var app = ClutterHuntApp.Interface;
        var wallet = app.GetModel<WalletModel>(); wallet.Coins.Value = 900;
        Fail(view); yield return new WaitForSecondsRealtime(.3f); var popup = Popup(view);
        var clear = popup.Find("PopupContent/Clear").GetComponent<Button>(); var close = popup.Find("PopupContent/Close").GetComponent<Button>();
        var subscription = wallet.Coins.Register(_ => { clear.onClick.Invoke(); close.onClick.Invoke(); });
        try { Click(clear.transform); } finally { subscription.UnRegister(); }
        for (var i = 0; i < 15; i++) yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level03"), "The synchronous coin callback cannot redirect a successful revival.");
        Assert.That(wallet.Coins.Value, Is.Zero); Assert.That(app.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Playing));
        Assert.That(app.GetModel<MenuModel>().Loading.Value, Is.False);
    }
}
#endif
