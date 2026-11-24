#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using GameFoundation.UI;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class EnergyShortagePopupPlayModeTests
{
    private sealed class Clock : IFoundationClock
    {
        public DateTimeOffset Now=new DateTimeOffset(2026,11,20,0,0,0,TimeSpan.Zero);
        public DateTimeOffset UtcNow=>Now;public float RealtimeSinceStartup=>0;
    }
    private object previous;private Action<ClutterHuntApp> patch;private Clock clock;
    private static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);clock=new Clock();
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IFoundationClock>(clock);};
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        var scene=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("ShortageCleanup");SceneManager.SetActiveScene(cleanup);
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static IArchitecture App=>ClutterHuntApp.Interface;
    private static MenuModel Menu=>App.GetModel<MenuModel>();
    private static WalletModel Wallet=>App.GetModel<WalletModel>();
    private static Transform MenuRoot=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Control(string path)=>MenuRoot.Find("Content/Layers/Pages/SafeArea/"+path);
    private static EnergyShortagePopupView Popup=>UnityEngine.Object.FindObjectOfType<EnergyShortagePopupView>();
    private static void EmptyEnergy(){while(Wallet.Energy.Value>0)Assert.That(App.SendCommand<bool>(new SpendEnergyCommand()),Is.True);}
    private static void Click(Transform target)
    {
        Assert.That(target,Is.Not.Null);Canvas.ForceUpdateCanvases();var r=(RectTransform)target;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty,target.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(target.gameObject),target.name);
    }
    [UnityTest] public IEnumerator LevelsCancelReuseLoadingAndNaturalRecoveryRestoreInput()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;EmptyEnergy();
        Click(Control("Navigation/LevelsTab"));yield return new WaitForSecondsRealtime(.3f);
        Assert.That(UnityEngine.Object.FindObjectsOfType<EnergyShortagePopupView>(true),Is.Empty);
        Click(Control("PageContent/LevelsContent/Level01"));yield return null;
        var popup=Popup;Assert.That(popup,Is.Not.Null);var id=popup.GetInstanceID();
        var coins=Wallet.Coins.Value;Control("Navigation/HomeTab").GetComponent<Button>().onClick.Invoke();
        Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Levels));
        Assert.That(App.SendCommand<bool>(new OpenGameSceneCommand(0)),Is.False);
        App.SendCommand(new SetSettingsOpenCommand(true));App.SendCommand(new SetShopPurchaseOpenCommand(true));App.SendCommand(new SetLevelQuitOpenCommand(true));
        Assert.That(Menu.SettingsOpen.Value||Menu.ShopPurchaseOpen.Value||Menu.LevelQuitOpen.Value,Is.False);
        Menu.Loading.Value=true;popup.transform.Find("PopupContent/Buy").GetComponent<Button>().onClick.Invoke();
        popup.transform.Find("PopupContent/Close").GetComponent<Button>().onClick.Invoke();
        Assert.That(popup.IsOpen,Is.True);Assert.That(Wallet.Coins.Value,Is.EqualTo(coins));Menu.Loading.Value=false;
        Click(popup.transform.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
        Assert.That(Menu.EnergyShortageOpen.Value,Is.False);Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Levels));
        Click(Control("PageContent/LevelsContent/Level01"));yield return null;Assert.That(Popup.GetInstanceID(),Is.EqualTo(id));
        clock.Now=clock.Now.AddMinutes(14);yield return new WaitForSecondsRealtime(1.1f);
        Assert.That(popup.transform.Find("PopupContent/Inset/Timer/Value").GetComponent<Text>().text,Is.EqualTo("01:00"));
        clock.Now=clock.Now.AddMinutes(1);yield return new WaitForSecondsRealtime(1.2f);
        Assert.That(popup.IsOpen,Is.False);Assert.That(Menu.EnergyShortageOpen.Value,Is.False);Assert.That(Wallet.Energy.Value,Is.EqualTo(1));
        Assert.That(Wallet.Coins.Value,Is.EqualTo(coins));Assert.That(MenuRoot.Find("Content/Layers/Pages").GetComponent<CanvasGroup>().interactable,Is.True);
    }
    [UnityTest] public IEnumerator MissingWrongResourceAndHostAllowRetryThenOwnerCleanup()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;EmptyEnergy();
        var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();var key=typeof(MainMenuView).GetField("energyShortageResource",Flags);
        foreach(var value in new[]{"Prefabs/UI/Popups/MissingForTest",SettingsPopupView.ResourceKey})
        {
            key.SetValue(view,value);Click(Control("PageContent/HomeContent/PlayButton"));yield return null;
            Assert.That(Menu.EnergyShortageOpen.Value,Is.False);Assert.That(Popup,Is.Null);Assert.That(Wallet.Energy.Value,Is.Zero);
            Assert.That(MenuRoot.Find("Content/Layers/Pages").GetComponent<CanvasGroup>().interactable,Is.True);
        }
        key.SetValue(view,EnergyShortagePopupView.ResourceKey);var host=typeof(MainMenuView).GetField("popupHost",Flags);var parent=host.GetValue(view);
        host.SetValue(view,null);Click(Control("PageContent/HomeContent/PlayButton"));yield return null;
        Assert.That(Menu.EnergyShortageOpen.Value,Is.False);Assert.That(Popup,Is.Null);host.SetValue(view,parent);
        Click(Control("PageContent/HomeContent/PlayButton"));yield return null;Assert.That(Popup,Is.Not.Null);var popup=Popup;
        view.enabled=false;yield return null;Assert.That(popup.IsOpen,Is.False);Assert.That(Menu.EnergyShortageOpen.Value,Is.False);
        Assert.That(App.GetUtility<UiPopupRouter>().ActiveView,Is.Null);view.enabled=true;
        Click(Control("PageContent/HomeContent/PlayButton"));yield return null;Assert.That(Popup,Is.SameAs(popup));
        yield return GameplayTestSupport.LoadLevel(1);yield return null;
        Assert.That(Menu.EnergyShortageOpen.Value,Is.False);Assert.That(popup==null,Is.True);Assert.That(App.GetUtility<UiPopupRouter>().ActiveView,Is.Null);
    }
    [UnityTest] public IEnumerator InsufficientCoinsOpenShopAndFailedReplayRestoresResult()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;EmptyEnergy();
        Click(Control("PageContent/HomeContent/PlayButton"));yield return null;Click(Popup.transform.Find("PopupContent/Buy"));yield return new WaitForSecondsRealtime(.18f);
        Assert.That(Wallet.Coins.Value,Is.EqualTo(700));Assert.That(Wallet.Energy.Value,Is.EqualTo(5));
        EmptyEnergy();Click(Control("PageContent/HomeContent/PlayButton"));yield return null;
        Click(Popup.transform.Find("PopupContent/Buy"));yield return new WaitForSecondsRealtime(.35f);Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Shop));
        Assert.That(Wallet.Coins.Value,Is.EqualTo(700));Assert.That(Wallet.Energy.Value,Is.Zero);Assert.That(Menu.Notice.Value,Is.Null.Or.Empty);
        yield return GameplayTestSupport.LoadLevel(1);for(var i=0;i<8;i++)yield return null;
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var model=App.GetModel<LevelModel>();var definition=model.Definition;
        typeof(LevelModel).GetProperty("Status").SetValue(model,LevelStatus.Failed);
        typeof(FirstLevelView).GetMethod("ShowResult",Flags).Invoke(view,null);yield return null;
        var result=view.transform.Find("Safe Area/Layers/Popups/Result Modal");Click(result.Find("PopupContent/Replay"));yield return null;
        Assert.That(Popup,Is.Not.Null);Assert.That(result.GetComponent<CanvasGroup>().blocksRaycasts,Is.False);
        result.Find("PopupContent/Replay").GetComponent<Button>().onClick.Invoke();
        Assert.That(model.Definition,Is.SameAs(definition));Assert.That(Wallet.Energy.Value,Is.Zero);
        Click(Popup.transform.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
        Assert.That(result.gameObject.activeSelf,Is.True);Assert.That(result.GetComponent<CanvasGroup>().blocksRaycasts,Is.True);
        Click(result.Find("PopupContent/Replay"));yield return new WaitForSecondsRealtime(.3f);
        Click(Popup.transform.Find("PopupContent/Buy"));yield return GameplayTestSupport.WaitForMenuReady();
        Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Shop));Assert.That(Wallet.Coins.Value,Is.EqualTo(700));Assert.That(Wallet.Energy.Value,Is.Zero);
    }
    [UnityTest] public IEnumerator PlusRoutesShopAndManualRefillUsesLiveCountTimerAndFullGuard()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
        Assert.That(Control("WalletHud/Energy/Add").gameObject.activeSelf,Is.False,"Full energy hides the add badge on initial load.");
        var coins=Wallet.Coins.Value;Click(Control("WalletHud/Coins/Add"));yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Shop));Assert.That(Wallet.Coins.Value,Is.EqualTo(coins));
        Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);
        App.SendCommand<bool>(new SpendEnergyCommand());App.SendCommand<bool>(new SpendEnergyCommand());clock.Now=clock.Now.AddSeconds(65);
        yield return null;Click(Control("WalletHud/Energy/Add"));yield return new WaitForSecondsRealtime(.3f);var popup=Popup;var id=popup.GetInstanceID();
        Assert.That(popup.transform.Find("PopupContent/TitleBar/Title").GetComponent<Text>().text,Is.EqualTo("More Lives"));
        Assert.That(popup.transform.Find("PopupContent/Inset/Heart/Count").GetComponent<Text>().text,Is.EqualTo("3"));
        Assert.That(popup.transform.Find("PopupContent/Inset/Timer/Value").GetComponent<Text>().text,Is.EqualTo("13:55"));
        Assert.That(popup.transform.Find("PopupContent/Buy/Caption").GetComponent<Text>().text,Is.EqualTo("Refill"));
        yield return new WaitForSecondsRealtime(1.05f);
        Assert.That(Control("WalletHud/Energy/AmountPanel/Balance").GetComponent<Text>().text,Is.EqualTo("13:55"));
        Click(popup.transform.Find("PopupContent/Buy"));popup.transform.Find("PopupContent/Buy").GetComponent<Button>().onClick.Invoke();
        Assert.That(Wallet.Energy.Value,Is.EqualTo(5));Assert.That(Wallet.Coins.Value,Is.EqualTo(coins-900));
        yield return new WaitForSecondsRealtime(.2f);Assert.That(Menu.EnergyShortageOpen.Value,Is.False);
        Assert.That(Control("WalletHud/Energy/AmountPanel/Balance").GetComponent<Text>().text,Is.EqualTo("FULL"));
        var add=Control("WalletHud/Energy/Add");Assert.That(add.gameObject.activeInHierarchy,Is.False);
        add.GetComponent<Button>().onClick.Invoke();Assert.That(popup.IsOpen,Is.False);Assert.That(Wallet.Coins.Value,Is.EqualTo(coins-900));
        App.SendCommand<bool>(new SpendEnergyCommand());Assert.That(add.gameObject.activeInHierarchy,Is.True);
        yield return null;Click(add);yield return new WaitForSecondsRealtime(.3f);Assert.That(Popup.GetInstanceID(),Is.EqualTo(id));
        Click(popup.transform.Find("PopupContent/Buy"));yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Shop));Assert.That(Menu.EnergyShortageOpen.Value,Is.False);
        Assert.That(Wallet.Coins.Value,Is.EqualTo(coins-900));Assert.That(Wallet.Energy.Value,Is.EqualTo(4));Assert.That(Menu.Notice.Value,Is.Null.Or.Empty);
    }
    [UnityTest] public IEnumerator ManualPopupUpdatesAcrossNaturalRecoveryAndCancelsShopWhenOwnerDisables()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
        App.SendCommand<bool>(new SpendEnergyCommand());App.SendCommand<bool>(new SpendEnergyCommand());
        yield return null;Click(Control("WalletHud/Energy/Add"));yield return new WaitForSecondsRealtime(.3f);var popup=Popup;
        clock.Now=clock.Now.AddMinutes(15);yield return new WaitForSecondsRealtime(1.1f);
        Assert.That(popup.IsOpen,Is.True);Assert.That(popup.transform.Find("PopupContent/Inset/Heart/Count").GetComponent<Text>().text,Is.EqualTo("4"));
        clock.Now=clock.Now.AddMinutes(15);yield return new WaitForSecondsRealtime(1.1f);
        Assert.That(popup.IsOpen,Is.True);Assert.That(popup.transform.Find("PopupContent/Inset/Timer/Value").GetComponent<Text>().text,Is.EqualTo("FULL"));
        Assert.That(Control("WalletHud/Energy/Add").gameObject.activeInHierarchy,Is.False,"Natural recovery to full hides the add badge.");
        Assert.That(popup.transform.Find("PopupContent/Buy").GetComponent<Button>().interactable,Is.False);
        Click(popup.transform.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.2f);
        App.SendCommand<bool>(new SpendEnergyCommand());Wallet.Coins.Value=0;
        yield return null;Click(Control("WalletHud/Energy/Add"));yield return new WaitForSecondsRealtime(.3f);Click(popup.transform.Find("PopupContent/Buy"));
        UnityEngine.Object.FindObjectOfType<MainMenuView>().enabled=false;yield return new WaitForSecondsRealtime(.25f);
        Assert.That(Menu.Selected.Value,Is.EqualTo(MenuTab.Home));Assert.That(Menu.EnergyShortageOpen.Value,Is.False);
    }
    [UnityTest] public IEnumerator ArtworkAndInputFitMenuAndNextAtBothPortraitRatios()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Energy shortage verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                foreach(var scene in new[]{"MainMenu","Level03"})
                {
                    yield return GameplayTestSupport.LoadSceneOrLevel(scene);for(var i=0;i<12;i++)yield return null;EmptyEnergy();
                    Transform result=null;
                    if(scene=="MainMenu")Click(Control("PageContent/HomeContent/PlayButton"));
                    else
                    {
                        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var model=App.GetModel<LevelModel>();
                        typeof(LevelModel).GetProperty("Status").SetValue(model,LevelStatus.Won);
                        typeof(FirstLevelView).GetMethod("ShowResult",Flags).Invoke(view,null);yield return null;
                        result=view.transform.Find("Safe Area/Layers/Popups/Victory Settlement Popup");
                        Assert.That(result,Is.Not.Null);Click(result.Find("DimBackground"));yield return null;
                        Click(result.Find("PopupContent/Settlement/Continue"));
                        var rewardDeadline=Time.realtimeSinceStartup+3f;while(!Menu.EnergyShortageOpen.Value&&Time.realtimeSinceStartup<rewardDeadline)yield return null;
                    }
                    for(var i=0;i<5;i++)yield return null;Canvas.ForceUpdateCanvases();var popup=Popup;Assert.That(popup,Is.Not.Null,scene);
                    var popupMotion=popup.GetComponent<UiPopupMotion>();while(popupMotion.IsAnimating)yield return null;
                    var content=popup.transform.Find("PopupContent");Assert.That(popup.GetComponentsInChildren<Canvas>(true),Is.Empty);
                    Assert.That(content.Find("TitleBar/Title").GetComponent<Text>().text,Is.EqualTo("More Lives"));
                    Assert.That(content.Find("Inset/Message").GetComponent<Text>().text,Is.EqualTo("Time to next life:"));
                    Assert.That(content.Find("Inset/Timer/Value").GetComponent<Text>().text,Is.EqualTo("15:00"));
                    Assert.That(content.Find("Buy/Price").GetComponent<Text>().text,Is.EqualTo("900"));
                    foreach(var r in new[]{(RectTransform)content,(RectTransform)content.Find("TitleBar"),(RectTransform)content.Find("Close"),(RectTransform)content.Find("Buy")})
                    {
                        var corners=new Vector3[4];r.GetWorldCorners(corners);foreach(var corner in corners)
                        {var p=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(p.x,Is.InRange(0f,(float)viewport.x),r.name);Assert.That(p.y,Is.InRange(0f,(float)viewport.y),r.name);}
                    }
                    foreach(var label in content.GetComponentsInChildren<Text>()){Assert.That(label.font.name,Does.Contain("Mikado"));Assert.That(label.cachedTextGenerator.vertexCount,Is.GreaterThan(0),label.text);}
                    var dim=(RectTransform)popup.transform.Find("DimBackground");var dc=new Vector3[4];dim.GetWorldCorners(dc);
                    Assert.That(dc[0].x,Is.LessThanOrEqualTo(1));Assert.That(dc[0].y,Is.LessThanOrEqualTo(1));
                    Assert.That(dc[2].x,Is.GreaterThanOrEqualTo(viewport.x-1));Assert.That(dc[2].y,Is.GreaterThanOrEqualTo(viewport.y-1));
                    var outside=new PointerEventData(EventSystem.current){position=new Vector2(12,12)};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(outside,hits);
                    Assert.That(hits,Is.Not.Empty);Assert.That(hits[0].gameObject,Is.SameAs(dim.gameObject));
                    System.IO.Directory.CreateDirectory("/private/tmp/clutter-energy-shortage");
                    var file="/private/tmp/clutter-energy-shortage/"+scene+"-"+viewport.x+"x"+viewport.y+".png";
                    ScreenCapture.CaptureScreenshot(file);for(var i=0;i<15;i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                    Click(content.Find("Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;Assert.That(Menu.EnergyShortageOpen.Value,Is.False);
                    if(result!=null)Assert.That(result.GetComponent<CanvasGroup>().interactable,Is.True);
                }
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
