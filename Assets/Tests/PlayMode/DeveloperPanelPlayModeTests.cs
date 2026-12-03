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
public sealed class DeveloperPanelPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;private MemorySaveStore store;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static IArchitecture App=>ClutterHuntApp.Interface;
    private static Transform Root=>UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().FirstOrDefault(x=>x.GetType().Name=="DeveloperPanelView")?.transform;
    private static Transform Window=>Root.Find("Overlay/Safe Area/Window");
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);store=new MemorySaveStore();ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(store);}
    [UnityTearDown]public IEnumerator Cleanup()
    {
        App.SendCommand<bool>(new SetDeveloperPanelOpenCommand(false));yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static void Click(Transform target)
    {
        Canvas.ForceUpdateCanvases();Assert.That(target,Is.Not.Null);var rect=(RectTransform)target;
        var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Assert.That(hits,Is.Not.Empty, $"{target.name} at {pointer.position}, screen {Screen.width}x{Screen.height}");
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler),Is.EqualTo(target.gameObject), "hit="+hits[0].gameObject.name+" active="+target.gameObject.activeInHierarchy+" depth="+target.GetComponent<Graphic>().depth+" enabled="+target.GetComponent<Button>().interactable);
    }
    private static IEnumerator Open()
    {Assert.That(Root,Is.Not.Null,"Development-only persistent host is missing.");typeof(DeveloperPanelView).GetMethod("SetOpen",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(Root.GetComponent<DeveloperPanelView>(),new object[]{true});yield return null;Assert.That(App.GetModel<MenuModel>().DeveloperPanelOpen.Value,Is.True);}
    [UnityTest]public IEnumerator GlobalEntryOpensFromMainMenuAndGameplay()
    {
        UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Repaint();
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return GameplayTestSupport.WaitForMenuReady();
        for (var frame = 0; frame < 8; frame++) yield return null;
        var root = Root;
        Assert.That(root, Is.Not.Null);
        var entry = root.Find("Safe Area/DEV");
        Assert.That(entry.gameObject.activeInHierarchy, Is.True, "The global DEV entry is visible on MainMenu.");
        Assert.That(((RectTransform)entry).anchorMax.x, Is.Zero);
        Click(entry);
        Assert.That(App.GetModel<MenuModel>().DeveloperPanelOpen.Value, Is.True);
        yield return null;
        Click(Window.Find("Close"));
        Assert.That(App.GetModel<MenuModel>().DeveloperPanelOpen.Value, Is.False);

        yield return GameplayTestSupport.LoadLevel(1);
        for (var frame = 0; frame < 8; frame++) yield return null;
        Assert.That(Root, Is.SameAs(root));
        Assert.That(entry.gameObject.activeInHierarchy, Is.True, "The same DEV entry is visible during gameplay.");
        Assert.That(((RectTransform)entry).anchorMax.x, Is.EqualTo(1f));
        Click(entry);
        Assert.That(App.GetModel<MenuModel>().DeveloperPanelOpen.Value, Is.True);
        yield return null;
        Click(Window.Find("Close"));
        Assert.That(App.GetModel<MenuModel>().DeveloperPanelOpen.Value, Is.False);
    }
    [UnityTest]public IEnumerator PersistentActualButtonsGrantJumpRestartAndUnlockWithoutEnergyCharge()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();yield return Open();var id=Root.GetInstanceID();
        Assert.That(Window.GetComponentsInChildren<Text>(true).All(t=>t.font.name=="MikadoBlack"),Is.True);
        Assert.That(Window.Find("Levels").GetComponentsInChildren<Button>().Select(b=>b.name),Is.EquivalentTo(Enumerable.Range(1,7).Select(n=>"Level"+n.ToString("00"))));
        Canvas.ForceUpdateCanvases();foreach(var button in Window.GetComponentsInChildren<Button>())
        {
            var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
            foreach(var corner in corners){var point=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(point.x,Is.InRange(0f,(float)Screen.width));Assert.That(point.y,Is.InRange(0f,(float)Screen.height));}
        }
        System.IO.Directory.CreateDirectory("/private/tmp/developer-panel");ScreenCapture.CaptureScreenshot("/private/tmp/developer-panel/panel.png");for(var f=0;f<10;f++)yield return null;
        Click(Window.Find("Actions/Coins"));Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(2600));
        App.GetModel<WalletModel>().Energy.Value=4;Click(Window.Find("Actions/Energy"));Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        Click(Window.Find("Actions/UnlockAll"));Assert.That(App.GetModel<ProgressModel>().PlayableLevel,Is.EqualTo(7));
        App.GetModel<WalletModel>().Energy.Value=0;var generation=App.GetModel<LevelModel>().ReadyGeneration;
        Click(Window.Find("Levels/Level07"));yield return GameplayTestSupport.WaitForLevelReady(7,generation);
        Assert.That(Root.GetInstanceID(),Is.EqualTo(id));Assert.That(UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().Count(x=>x.GetType().Name=="DeveloperPanelView"),Is.EqualTo(1));
        yield return Open();generation=App.GetModel<LevelModel>().ReadyGeneration;Click(Window.Find("Actions/Restart"));yield return GameplayTestSupport.WaitForLevelReady(7,generation);Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.Zero);
    }
    [UnityTest]public IEnumerator OpenPanelPausesRoundAndBlocksBoardThenWinUsesExistingTwoStageSettlement()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return Open();var model=App.GetModel<LevelModel>();var before=model.ElapsedSeconds;var items=model.RemainingCount;
        yield return new WaitForSecondsRealtime(.35f);Assert.That(model.ElapsedSeconds,Is.EqualTo(before).Within(.01));
        App.SendCommand<Pickup>(new PickLevelItemCommand(model.Definition.placements[0].position));Assert.That(model.RemainingCount,Is.EqualTo(items));
        Click(Window.Find("Actions/Win"));yield return new WaitForSecondsRealtime(.35f);
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var popup=view.transform.Find("Safe Area/Layers/Popups/Victory Settlement Popup");
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.RemainingCount,Is.Zero);Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.EqualTo(1));
        Assert.That(popup,Is.Not.Null);Assert.That(popup.Find("PopupContent/Celebration").gameObject.activeSelf,Is.True);
        Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.4f);Assert.That(popup.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
        var generation=model.ReadyGeneration;Click(popup.Find("PopupContent/Settlement/Continue"));yield return GameplayTestSupport.WaitForLevelReady(2,generation);
    }
    [UnityTest]public IEnumerator UnderlyingPopupInputIsBlockedThroughDeveloperCloseFrame()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;var menu=App.GetModel<MenuModel>();
        var owner=UnityEngine.Object.FindObjectOfType<MainMenuView>().transform.Find("Content/Layers/Popups");
        var shop=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(ShopPurchasePopupView.ResourceKey),owner).GetComponent<ShopPurchasePopupView>();
        shop.Initialize(_=>menu.ShopPurchaseOpen.Value=false);menu.ShopPurchaseOpen.Value=true;shop.Open(null);
        yield return Open();
        typeof(ShopPurchasePopupView).GetMethod("CloseFromInput",flags).Invoke(shop,null);Assert.That(shop.IsOpen,Is.True,"DEV must own underlying popup input.");
        App.SendCommand<bool>(new SetDeveloperPanelOpenCommand(false));typeof(ShopPurchasePopupView).GetMethod("CloseFromInput",flags).Invoke(shop,null);
        Assert.That(shop.IsOpen,Is.True,"The same Escape close frame must remain consumed.");yield return null;
        typeof(ShopPurchasePopupView).GetMethod("CloseFromInput",flags).Invoke(shop,null);Assert.That(shop.IsOpen,Is.False);yield return new WaitForSecondsRealtime(.18f);
        var shortage=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(EnergyShortagePopupView.ResourceKey),owner).GetComponent<EnergyShortagePopupView>();
        typeof(EnergyShortagePopupView).GetMethod("Initialize",flags).Invoke(shortage,new object[]{(Action<EnergyShortagePopupView>)(_=>menu.EnergyShortageOpen.Value=false),(Action)(()=>{})});
        menu.EnergyShortageOpen.Value=true;shortage.Open(null);yield return Open();
        typeof(EnergyShortagePopupView).GetMethod("CloseFromInput",flags).Invoke(shortage,null);Assert.That(shortage.IsOpen,Is.True);
        App.SendCommand<bool>(new SetDeveloperPanelOpenCommand(false));typeof(EnergyShortagePopupView).GetMethod("CloseFromInput",flags).Invoke(shortage,null);Assert.That(shortage.IsOpen,Is.True);
        yield return null;typeof(EnergyShortagePopupView).GetMethod("CloseFromInput",flags).Invoke(shortage,null);Assert.That(shortage.IsOpen,Is.False);
    }
    [UnityTest]public IEnumerator GameplayPopupGroupsGateAndHostDisableReleasesPause()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return Open();
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var layers=view.transform.Find("Safe Area/Layers");
        Assert.That(layers.Find("Popups").GetComponent<CanvasGroup>().interactable,Is.False);
        var host=Root.gameObject;host.SetActive(false);Assert.That(App.GetModel<MenuModel>().DeveloperPanelOpen.Value,Is.False);
        var before=App.GetModel<LevelModel>().ElapsedSeconds;yield return new WaitForSecondsRealtime(.2f);
        Assert.That(App.GetModel<LevelModel>().ElapsedSeconds,Is.GreaterThan(before));host.SetActive(true);
    }
    [UnityTest]public IEnumerator ResetConfirmationCancelAndConfirmUseIsolatedSaveAndReturnHome()
    {
        yield return GameplayTestSupport.LoadLevel(3);yield return Open();Click(Window.Find("Actions/Coins"));Click(Window.Find("Actions/UnlockAll"));
        Click(Window.Find("Actions/ResetSave"));yield return null;Assert.That(Window.Find("Confirm").gameObject.activeSelf,Is.True);Click(Window.Find("Confirm/CancelReset"));yield return null;
        Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(2600));Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.EqualTo(6));
        Click(Window.Find("Actions/ResetSave"));yield return null;Click(Window.Find("Confirm/ConfirmReset"));yield return GameplayTestSupport.WaitForMenuReady();
        Assert.That(App.GetModel<LevelModel>().CurrentLevel,Is.Zero);Assert.That(App.GetModel<ProgressModel>().CompletedThrough.Value,Is.Zero);Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1600));Assert.That(App.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        Assert.That(App.GetModel<MenuModel>().Notice.Value,Is.EqualTo("Save reset."));
        foreach(var key in new[]{"clutter-hunt-wallet","clutter-hunt-progress","clutter-hunt-settings"})Assert.That(store.TryReadBackup(key,out _),Is.False);
    }
}
#endif
