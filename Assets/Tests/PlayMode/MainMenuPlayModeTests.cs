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

public sealed class MainMenuPlayModeTests
{
    private object previous;
    private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo ArchitectureField => typeof(Architecture<ClutterHuntApp>)
        .GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous=ArchitectureField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;
        ArchitectureField.SetValue(null,null);
        ClutterHuntApp.OnRegisterPatch=app=>app.RegisterUtility<ISaveStore>(new MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();
        var cleanup=SceneManager.CreateScene("MenuTestCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        ArchitectureField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    private static Transform Root => UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Control(string path)=>Root.Find("Content/Layers/Pages/SafeArea/"+path);
    [UnityTest] public IEnumerator NavigationBouncesOnlyWhenSwitchingAndRepeatClickStaysStill()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return new WaitForSecondsRealtime(.35f);
        var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();view.enabled=false;
        var advance=typeof(MainMenuView).GetMethod("AdvanceSelection",BindingFlags.Instance|BindingFlags.NonPublic);
        foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
        {
            var icon=(RectTransform)Control("Navigation/"+name+"Tab/Icon");var caption=(RectTransform)Control("Navigation/"+name+"Tab/CaptionGroup");
            var iconScale=icon.localScale;var captionScale=caption.localScale;
            Click(Control("Navigation/"+name+"Tab"));var peak=icon.localScale.y;var trough=peak;var captionPeak=caption.localScale.y;
            for(var i=0;i<120;i++)
            {
                advance.Invoke(view,new object[]{1f/120});peak=Mathf.Max(peak,icon.localScale.y);trough=Mathf.Min(trough,icon.localScale.y);captionPeak=Mathf.Max(captionPeak,caption.localScale.y);
            }
            Assert.That(peak,Is.GreaterThan(iconScale.y*1.03f),"Switching must bounce the newly selected icon: "+name);
            Assert.That(trough,Is.LessThan(iconScale.y*.999f),"A short rebound follows overshoot");
            Assert.That(captionPeak,Is.GreaterThan(captionScale.y*1.05f),"Caption must have its own elastic pop on switching");
            Assert.That(icon.localScale,Is.EqualTo(iconScale));
            captionScale=caption.localScale;
            var iconPosition=icon.anchoredPosition;var captionPosition=caption.anchoredPosition;
            Click(Control("Navigation/"+name+"Tab"));
            for(var i=0;i<120;i++)
            {
                advance.Invoke(view,new object[]{1f/120});
                Assert.That(icon.localScale,Is.EqualTo(iconScale),"Repeating the selected tab must not bounce: "+name);
                Assert.That(caption.localScale,Is.EqualTo(captionScale));
                Assert.That(icon.anchoredPosition,Is.EqualTo(iconPosition));Assert.That(caption.anchoredPosition,Is.EqualTo(captionPosition));
            }
        }
        var oldTime=Time.timeScale;Time.timeScale=0;
        try
        {
            foreach(var name in new[]{"Shop","Team","Shop","Home"}){Click(Control("Navigation/"+name+"Tab"));advance.Invoke(view,new object[]{1f/60});}
            for(var i=0;i<120;i++)advance.Invoke(view,new object[]{1f/120});
            Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Home));
            foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
                Assert.That(Control("Navigation/"+name+"Tab/Icon").localScale,Is.EqualTo(Vector3.one),"No stale stretch after interruption");
        }
        finally{Time.timeScale=oldTime;}
    }
    [UnityTest] public IEnumerator AllTabsUseActualPointerHitsAndInterruptedAnimationSettles()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var names=new[]{"Shop","Rank","Home","Team","Levels"};
        foreach(var name in names)
        {
            Click(Control("Navigation/"+name+"Tab"));yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(Control("PageContent/"+name+"Content").gameObject.activeSelf,Is.True);
            foreach(var other in names)
            {
                var alpha=Control("Navigation/"+other+"Tab/CaptionGroup").GetComponent<CanvasGroup>().alpha;
                Assert.That(alpha,Is.EqualTo(other==name?1:0).Within(0.001f));
                Assert.That(Control("PageContent/"+other+"Content").gameObject.activeSelf,Is.EqualTo(other==name));
            }
        }
        Click(Control("Navigation/ShopTab"));yield return null;
        Click(Control("Navigation/TeamTab"));yield return null;
        Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(0.25f);
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Home));
        Assert.That(Control("Navigation/HomeTab/CaptionGroup").GetComponent<CanvasGroup>().alpha,Is.EqualTo(1));
        Assert.That(Root.Find("Content/Layers/Pages/Background/HomeBackground").gameObject.activeSelf,Is.True);
        Assert.That(Root.Find("Content/Layers/Pages/Background/CommonBackground").gameObject.activeSelf,Is.False);
    }
    [UnityTest] public IEnumerator ZeroEnergyPlayShowsLiveTimerAnd900CoinsRefillsWithoutStarting()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<10;i++)yield return null;
        var app=ClutterHuntApp.Interface;for(var i=0;i<5;i++)Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.True);
        Click(Control("PageContent/HomeContent/PlayButton"));for(var i=0;i<3;i++)yield return null;
        Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);
        var popup=Root.Find("Content/Layers/Popups/EnergyShortagePopup(Clone)");
        Assert.That(popup,Is.Not.Null,"Zero energy should show the requested play restriction popup.");
        Assert.That(popup.Find("PopupContent/Inset/Timer/Value").GetComponent<Text>().text,Is.EqualTo("15:00"));
        Click(popup.Find("PopupContent/Buy"));yield return new WaitForSecondsRealtime(.18f);
        Assert.That(app.GetModel<WalletModel>().Coins.Value,Is.EqualTo(700));Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));
        popup.Find("PopupContent/Buy").GetComponent<Button>().onClick.Invoke();
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(5));Assert.That(popup.gameObject.activeSelf,Is.False);
        Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));
    }
    [UnityTest] public IEnumerator StartOpensLabelledLevelAndReturningHomeKeepsProgress()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        Assert.That(Control("PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>().text,Is.EqualTo("Level 1"));
        Click(Control("PageContent/HomeContent/PlayButton"));
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value,Is.True);
        Assert.That(ClutterHuntApp.Interface.SendCommand<bool>(new OpenGameSceneCommand()),Is.False);
        yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);yield return null;
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Assert.That(view,Is.Not.Null);
        Assert.That(view.transform.Find("Safe Area/Layers/HUD/Header"), Is.Null);
        Assert.That(ClutterHuntApp.Interface.SendCommand<bool>(new OpenGameSceneCommand(0)), Is.True);
        yield return WaitForScene("MainMenu");yield return null;
        Assert.That(Control("PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>().text,Is.EqualTo("Level 1"));
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value,Is.False);
    }
    [UnityTest] public IEnumerator HomeLabelAndMapProgressFollowRealVictory()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var app=ClutterHuntApp.Interface;
        var wallet=app.GetModel<WalletModel>();
        Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.True);
        Assert.That(wallet.Energy.Value,Is.EqualTo(4));
        var definition=new LevelDefinition{
            title="Test",shapes=new[]{new LevelShape {category=1,outline=new[]{new Vector2(-20,-20),new Vector2(20,-20),new Vector2(20,20),new Vector2(-20,20)}}},
            placements=new[]{new LevelPlacement {shape=0,scale=Vector2.one}},orders=new[]{new LevelOrder {category=1,target=1,label="A"}}
        };
        app.SendCommand(new StartLevelCommand(definition,1));app.SendCommand<Pickup>(new PickLevelItemCommand(Vector2.zero));
        Assert.That(wallet.Energy.Value,Is.EqualTo(5));
        Assert.That(Control("WalletHud/Energy/AmountPanel/Balance").GetComponent<Text>().text,Is.EqualTo("FULL"));
        Assert.That(Control("WalletHud/Energy/Add").gameObject.activeInHierarchy,Is.False);
        Assert.That(Control("PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>().text,Is.EqualTo("Level 2"));
        Click(Control("Navigation/LevelsTab"));yield return new WaitForSecondsRealtime(0.25f);
        Assert.That(Control("PageContent/LevelsContent/MapScroll/Viewport/Content/Map01/Progress/Count").GetComponent<Text>().text,Is.EqualTo("1/20"));
        Assert.That(Control("PageContent/LevelsContent").GetComponentsInChildren<Button>(true),Is.Empty);
        Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.25f);
        Click(Control("PageContent/HomeContent/PlayButton"));yield return GameplayTestSupport.WaitForLevelReady(2,beforeNavigation);yield return null;
        Assert.That(UnityEngine.Object.FindObjectOfType<FirstLevelView>(),Is.Not.Null);
    }
    [UnityTest] public IEnumerator ExistingNextLevelButtonAcceptsItsAuthoredScenePath()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return GameplayTestSupport.LoadLevel(1); yield return null;
        var app=ClutterHuntApp.Interface;
        var definition=new LevelDefinition{
            title="Test",shapes=new[]{new LevelShape {category=1,outline=new[]{new Vector2(-20,-20),new Vector2(20,-20),new Vector2(20,20),new Vector2(-20,20)}}},
            placements=new[]{new LevelPlacement {shape=0,scale=Vector2.one}},orders=new[]{new LevelOrder {category=1,target=1,label="A"}}
        };
        app.SendCommand(new StartLevelCommand(definition,1));app.SendCommand<Pickup>(new PickLevelItemCommand(Vector2.zero));
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        typeof(FirstLevelView).GetMethod("ShowResult",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
        yield return null;
        var popup=view.transform.Find("Safe Area/Layers/Popups/Victory Settlement Popup");
        Assert.That(popup,Is.Not.Null);Click(popup.Find("DimBackground"));yield return null;
        var next=popup.Find("PopupContent/Settlement/Continue");
        Assert.That(next.Find("Caption").GetComponent<Text>().text,Is.EqualTo("Continue"));
        beforeNavigation=app.GetModel<LevelModel>().ReadyGeneration;Click(next);yield return GameplayTestSupport.WaitForLevelReady(2,beforeNavigation);yield return null;
        Assert.That(UnityEngine.Object.FindObjectOfType<FirstLevelView>(),Is.Not.Null);
    }
    [UnityTest] public IEnumerator SingleOpaqueSelectionGlidesAndKeepsVelocityWhenRetargeted()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var nav=Control("Navigation");
        var frame=nav.Find("SelectionFrame");
        Assert.That(frame,Is.Not.Null,"A single shared selection surface must slide across the bar.");
        var selectedImage=frame.GetComponent<Image>();
        var count=0;foreach(var image in nav.GetComponentsInChildren<Image>())
            if(image.sprite!=null&&image.sprite.name=="SelectedTab")count++;
        Assert.That(count,Is.EqualTo(1));
        var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();
        var velocity=typeof(MainMenuView).GetField("highlightVelocity",BindingFlags.Instance|BindingFlags.NonPublic);
        Assert.That(velocity,Is.Not.Null);
        Click(Control("Navigation/ShopTab"));
        yield return new WaitForSecondsRealtime(0.05f);
        var before=((RectTransform)frame).anchoredPosition.x;
        var beforeVelocity=(float)velocity.GetValue(view);
        Assert.That(Mathf.Abs(beforeVelocity),Is.GreaterThan(0.1f));
        Click(Control("Navigation/TeamTab"));
        Assert.That(((RectTransform)frame).anchoredPosition.x,Is.EqualTo(before).Within(0.001f));
        Assert.That((float)velocity.GetValue(view),Is.EqualTo(beforeVelocity).Within(0.001f),"Retargeting must preserve momentum.");
        for(var i=0;i<15;i++)
        {
            Assert.That(selectedImage.color.a,Is.EqualTo(1f));
            var marker=(RectTransform)frame;var left=(RectTransform)nav.Find("TopEdgeLeft");var right=(RectTransform)nav.Find("TopEdgeRight");
            Assert.That(left.anchoredPosition.x+left.rect.width,Is.EqualTo(marker.anchoredPosition.x-marker.rect.width/2+1.5f).Within(0.1f));
            Assert.That(right.anchoredPosition.x,Is.EqualTo(marker.anchoredPosition.x+marker.rect.width/2-1.5f).Within(0.1f));
            yield return new WaitForSecondsRealtime(0.02f);
        }
        var tab=(RectTransform)Control("Navigation/TeamTab");
        Assert.That(((RectTransform)frame).anchoredPosition.x,Is.EqualTo(tab.anchoredPosition.x+tab.rect.width/2).Within(0.2f));
    }
    [UnityTest] public IEnumerator IdleSelectionStaysAlignedWhenCanvasViewportChanges()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var scaler=Root.GetComponent<CanvasScaler>();var reference=scaler.referenceResolution;
        var before=((RectTransform)Root).rect.width;
        scaler.referenceResolution=reference*1.25f;
        yield return null;yield return null;yield return null;
        Assert.That(((RectTransform)Root).rect.width,Is.GreaterThan(before*1.2f));
        var frame=(RectTransform)Control("Navigation/SelectionFrame");
        var tab=(RectTransform)Control("Navigation/HomeTab");
        Assert.That(frame.anchoredPosition.x,Is.EqualTo(tab.anchoredPosition.x+tab.rect.width/2).Within(0.2f));
        scaler.referenceResolution=reference;
    }
    [UnityTest] public IEnumerator DividersDoNotProtrudeAroundSelectedBackground()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        foreach(var name in new[]{"Home","Shop","Team","Levels"})
        {
            Click(Control("Navigation/"+name+"Tab"));
            for(var frame=0;frame<18;frame++)
            {
                var cap=(RectTransform)Control("Navigation/SelectionFrame");
                var min=cap.anchoredPosition.x-cap.rect.width/2-1.5f;
                var max=cap.anchoredPosition.x+cap.rect.width/2+1.5f;
                foreach(var tabName in new[]{"Shop","Rank","Home","Team"})
                {
                    var tab=(RectTransform)Control("Navigation/"+tabName+"Tab");
                    var line=tab.Find("Divider").GetComponent<Image>();
                    var boundary=tab.anchoredPosition.x+tab.rect.width;
                    if(boundary>=min&&boundary<=max)
                        Assert.That(line.enabled,Is.False,tabName+" separator must not show beside/through the selected image.");
                }
                yield return new WaitForSecondsRealtime(0.02f);
            }
        }
    }
    [UnityTest] public IEnumerator StartCaptionReferenceFitsOneAndThreeDigitLevelNames()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return new WaitForSecondsRealtime(.35f);
        var label=Control("PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>();
        var button=(RectTransform)label.transform.parent;var original=label.text;
        try
        {
            foreach(var text in new[]{"Level 1","Level 7","Level 199"})
            {
                label.text=text;Canvas.ForceUpdateCanvases();yield return null;Canvas.ForceUpdateCanvases();
                var mesh=label.canvasRenderer.GetMesh();Assert.That(mesh,Is.Not.Null);Assert.That(mesh.vertexCount,Is.GreaterThan(0));
                var min=Vector2.positiveInfinity;var max=Vector2.negativeInfinity;
                foreach(var vertex in mesh.vertices)
                {
                    var point=(Vector2)button.InverseTransformPoint(label.rectTransform.TransformPoint(vertex));
                    min=Vector2.Min(min,point);max=Vector2.Max(max,point);
                }
                Assert.That(min.x,Is.GreaterThan(button.rect.xMin+20));Assert.That(max.x,Is.LessThan(button.rect.xMax-20));
                Assert.That(min.y,Is.GreaterThan(18));Assert.That(max.y,Is.LessThan(button.rect.yMax-18));
                if(text=="Level 199")
                {
                    Assert.That(max.x-min.x,Is.InRange(255f,270f),"Reference width with dark-green effects");
                    Assert.That(max.y-min.y,Is.InRange(66f,73f),"Reference height with outline");
                }
            }
        }
        finally{label.text=original;}
    }
    [UnityTest] public IEnumerator MainMenuAndLevelLabelsUseSharedMikadoBlack()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        foreach(var label in Root.GetComponentsInChildren<Text>(true))
        {
            Assert.That(label.font.name,Is.EqualTo("MikadoBlack"),label.name);
            Assert.That(label.fontStyle,Is.EqualTo(FontStyle.Normal),label.name);
        }
        Canvas.ForceUpdateCanvases();
        var homeCaption=Control("Navigation/HomeTab/CaptionGroup/Caption").GetComponent<Text>();
        Assert.That(homeCaption.cachedTextGenerator.vertexCount,Is.GreaterThan(4),"The MikadoBlack caption must fit its line box.");
        yield return GameplayTestSupport.LoadLevel(1);yield return null;
        var level=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        foreach(var label in level.GetComponentsInChildren<Text>(true))
        {
            Assert.That(label.font.name,Is.EqualTo("MikadoBlack"),label.name);
            Assert.That(label.fontStyle,Is.EqualTo(FontStyle.Normal),label.name);
        }
        var text=level.GetComponentInChildren<Text>();
        text.font.RequestCharactersInTexture("关",32,FontStyle.Normal);
        Assert.That(text.font.GetCharacterInfo('关',out var glyph,32,FontStyle.Normal),Is.True,"Existing Chinese requires a fallback glyph.");
    }
    [UnityTest] public IEnumerator WalletHudRoutesPlusToShopAndRefillPersistsAcrossScenes()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var app=ClutterHuntApp.Interface;var wallet=app.GetModel<WalletModel>();
        Click(Control("WalletHud/Coins/Add"));yield return new WaitForSecondsRealtime(.3f);
        Assert.That(app.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Shop));Assert.That(wallet.Coins.Value,Is.EqualTo(1600));
        Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);
        Click(Control("PageContent/HomeContent/PlayButton"));yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);
        Assert.That(wallet.Energy.Value,Is.EqualTo(4));Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand(0)),Is.True);
        yield return WaitForScene("MainMenu");yield return null;
        Click(Control("WalletHud/Energy/Add"));yield return new WaitForSecondsRealtime(.3f);
        var popup=UnityEngine.Object.FindObjectOfType<EnergyShortagePopupView>();Click(popup.transform.Find("PopupContent/Buy"));yield return new WaitForSecondsRealtime(.2f);
        Assert.That(wallet.Energy.Value,Is.EqualTo(5));Assert.That(wallet.Coins.Value,Is.EqualTo(700));
        Assert.That(Control("WalletHud/Energy/AmountPanel/Balance").GetComponent<Text>().text,Is.EqualTo("FULL"));
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;Assert.That(wallet.Coins.Value,Is.EqualTo(700));
    }
    [UnityTest] public IEnumerator ZeroEnergyBlocksStartAndPaidRefillAllowsEntry()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var app=ClutterHuntApp.Interface;var wallet=app.GetModel<WalletModel>();
        for(var i=0;i<5;i++)Assert.That(app.SendCommand<bool>(new SpendEnergyCommand()),Is.True);
        Click(Control("PageContent/HomeContent/PlayButton"));yield return new WaitForSecondsRealtime(.3f);
        var popup=UnityEngine.Object.FindObjectOfType<EnergyShortagePopupView>();Assert.That(popup,Is.Not.Null);
        Click(popup.transform.Find("PopupContent/Buy"));yield return new WaitForSecondsRealtime(.2f);
        Assert.That(wallet.Energy.Value,Is.EqualTo(5));Assert.That(wallet.Coins.Value,Is.EqualTo(700));
        Click(Control("PageContent/HomeContent/PlayButton"));yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);
        Assert.That(wallet.Energy.Value,Is.EqualTo(4));
    }
    [UnityTest] public IEnumerator RestartCostsOneAndInsufficientEnergyPreservesTheCurrentRound()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var app=ClutterHuntApp.Interface;Click(Control("PageContent/HomeContent/PlayButton"));
        yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);yield return null;
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var wallet=app.GetModel<WalletModel>();
        typeof(LevelModel).GetProperty("Status").SetValue(app.GetModel<LevelModel>(), LevelStatus.Failed);
        typeof(FirstLevelView).GetMethod("ShowResult", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
        yield return null;
        Click(view.transform.Find("Safe Area/Layers/Popups/Result Modal/PopupContent/Replay"));
        Assert.That(wallet.Energy.Value,Is.EqualTo(3));
        for(var i=0;i<3;i++)app.SendCommand<bool>(new SpendEnergyCommand());
        var remaining=typeof(LevelModel).GetField("remaining",BindingFlags.Instance|BindingFlags.NonPublic);
        var before=remaining.GetValue(app.GetModel<LevelModel>());
        typeof(LevelModel).GetProperty("Status").SetValue(app.GetModel<LevelModel>(), LevelStatus.Failed);
        typeof(FirstLevelView).GetMethod("ShowResult", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
        yield return null;
        Click(view.transform.Find("Safe Area/Layers/Popups/Result Modal/PopupContent/Replay"));
        Assert.That(wallet.Energy.Value,Is.Zero);
        Assert.That(remaining.GetValue(app.GetModel<LevelModel>()),Is.SameAs(before));
        var home=view.transform.Find("Safe Area/Layers/Popups/Result Modal/PopupContent/Insufficient Energy Home");
        Assert.That(home,Is.Not.Null,"A player with zero energy must be able to return to the menu from the blocked retry popup.");
        Assert.That(home.gameObject.activeInHierarchy,Is.True);
        var shortage=UnityEngine.Object.FindObjectOfType<EnergyShortagePopupView>();
        Assert.That(shortage,Is.Not.Null);yield return null;Click(shortage.transform.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);
        // A newly activated Graphic receives its raycast depth after a rendered frame.
        yield return null;
        Click(home);
        yield return WaitForScene("MainMenu");yield return null;
        Assert.That(wallet.Energy.Value,Is.Zero);
        Assert.That(Control("WalletHud/Energy/Add").gameObject.activeInHierarchy,Is.True);
    }
    [UnityTest] public IEnumerator SettingsLoadsOnDemandBlocksMenuAndReusesInstance()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var popupType=typeof(MainMenuView).Assembly.GetType("ClutterHunt.SettingsPopupView");
        Assert.That(popupType,Is.Not.Null,"Settings popup is missing.");
        Assert.That(UnityEngine.Object.FindObjectsOfType(popupType,true),Is.Empty);
        var gear=Control("SettingsButton");Assert.That(gear,Is.Not.Null);Click(gear);
        yield return null;
        var popups=UnityEngine.Object.FindObjectsOfType(popupType,true);
        Assert.That(popups,Has.Length.EqualTo(1));var popup=(UnityEngine.Component)popups[0];
        var id=popup.GetInstanceID();var content=popup.transform.Find("PopupContent");
        Assert.That(content.Find("TitleBar/Title").GetComponent<Text>().text,Is.EqualTo("Setting"));
        var names=new[]{"Music","Sound","Haptics"};
        for(var i=0;i<3;i++)
        {
            var control=content.Find("Inset/"+names[i]);
            Assert.That(control.Find("Caption").GetComponent<Text>().text,Is.EqualTo(names[i]));
            Assert.That(((RectTransform)control).anchoredPosition.x,Is.EqualTo((i-1)*165));
        }
        var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();var coins=wallet.Coins.Value;
        Control("WalletHud/Coins/Add").GetComponent<Button>().onClick.Invoke();
        Assert.That(wallet.Coins.Value,Is.EqualTo(coins));
        var tab=ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value;
        Control("Navigation/ShopTab").GetComponent<Button>().onClick.Invoke();
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value,Is.EqualTo(tab));
        Assert.That(ClutterHuntApp.Interface.SendCommand<bool>(new OpenGameSceneCommand()),Is.False);
        Click(content.Find("Contact"));Click(content.Find("Restore"));
        Assert.That(popup.gameObject.activeInHierarchy,Is.True);
        Click(content.Find("Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
        Assert.That(popup.gameObject.activeSelf,Is.False);
        Click(gear);yield return null;
        Assert.That(UnityEngine.Object.FindObjectsOfType(popupType,true),Has.Length.EqualTo(1));
        Assert.That(((UnityEngine.Component)UnityEngine.Object.FindObjectsOfType(popupType,true)[0]).GetInstanceID(),Is.EqualTo(id));
    }
    [UnityTest]public IEnumerator SettingsToggleUsesRedSlashAndMissingResourceCanRetry()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();
        var key=typeof(MainMenuView).GetField("settingsPopupResource",BindingFlags.Instance|BindingFlags.NonPublic);
        key.SetValue(view,"Prefabs/UI/Popups/MissingForTest");Click(Control("SettingsButton"));yield return null;
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.False);
        Assert.That(UnityEngine.Object.FindObjectsOfType<SettingsPopupView>(true),Is.Empty);
        var coins=ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value;Click(Control("WalletHud/Coins/Add"));
        Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value,Is.EqualTo(coins));
        key.SetValue(view,SettingsPopupView.ResourceKey);Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);Click(Control("SettingsButton"));yield return null;
        var popup=UnityEngine.Object.FindObjectOfType<SettingsPopupView>();var content=popup.transform.Find("PopupContent");
        Click(content.Find("Inset/Music"));yield return null;
        Assert.That(content.Find("Inset/Music/Off").gameObject.activeSelf,Is.True);
        Assert.That(content.Find("Inset/Music").GetComponent<Image>().color,Is.EqualTo(Color.white));
        Assert.That(ClutterHuntApp.Interface.GetModel<UserSettingsModel>().Music.Value,Is.False);
        Click(content.Find("Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
        content.Find("Inset/Music").GetComponent<Button>().onClick.Invoke();
        Assert.That(ClutterHuntApp.Interface.GetModel<UserSettingsModel>().Music.Value,Is.False);
        Click(Control("SettingsButton"));yield return null;
        Assert.That(content.Find("Inset/Music/Off").gameObject.activeSelf,Is.True);
        var point=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)Control("WalletHud/Coins/Add")).TransformPoint(((RectTransform)Control("WalletHud/Coins/Add")).rect.center));
        var data=new PointerEventData(EventSystem.current){position=point};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Assert.That(hits[0].gameObject.transform.IsChildOf(popup.transform),Is.True);
        yield return GameplayTestSupport.LoadLevel(1);yield return null;
        Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.False);
        Assert.That(ClutterHuntApp.Interface.GetUtility<GameFoundation.UI.UiPopupRouter>().ActiveView,Is.Null);
        Assert.That(UnityEngine.Object.FindObjectsOfType<SettingsPopupView>(true),Is.Empty);
    }
    [UnityTest]public IEnumerator ClosingSettingsDoesNotReleaseAnActiveLoadingGate()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;Click(Control("SettingsButton"));yield return null;
        var popup=UnityEngine.Object.FindObjectOfType<SettingsPopupView>();var model=ClutterHuntApp.Interface.GetModel<MenuModel>();
        model.Loading.Value=true;popup.Close();yield return new WaitForSecondsRealtime(.18f);
        Assert.That(Root.Find("Content/Layers/Pages").GetComponent<CanvasGroup>().interactable,Is.False);
        Assert.That(Root.Find("Content/Layers/Blockers").gameObject.activeInHierarchy,Is.True);
        model.Loading.Value=false;yield return null;
        Assert.That(Root.Find("Content/Layers/Pages").GetComponent<CanvasGroup>().interactable,Is.True);
        Click(Control("WalletHud/Coins/Add"));Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1600));
    }
    [UnityTest] public IEnumerator MenuEntryShowsTransitionUntilReadyAndChargesOnce()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        // ScreenCapture needs the rendered GameView, unlike the logic-only scene tests.
        var gameView=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));gameView.Repaint();
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<8;i++)yield return null;
        var root=Root;var app=ClutterHuntApp.Interface;
        Click(Control("PageContent/HomeContent/PlayButton"));
        var transition=root.Find("Content/Layers/Blockers/Transition");
        Assert.That(transition,Is.Not.Null,"Entry should display the supplied full-screen transition, not only the old shield.");
        Assert.That(transition.gameObject.activeInHierarchy,Is.True);
        Assert.That(root.Find("Content/Layers/Pages").GetComponent<CanvasGroup>().interactable,Is.False);
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(4));
        Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand()),Is.False);
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(4));
        var fullAt=-1f;var deadline=Time.realtimeSinceStartup+15;
        var capture=System.IO.Path.Combine(Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Application.temporaryCachePath,"Loading-Actual-100.png");
        if(System.IO.File.Exists(capture))System.IO.File.Delete(capture);
        while(SceneManager.GetActiveScene().name=="MainMenu"&&Time.realtimeSinceStartup<deadline)
        {
            if(transition!=null&&transition.Find("ProgressFrame/Percent").GetComponent<Text>().text=="100%"&&fullAt<0)
            {
                fullAt=Time.realtimeSinceStartup;ScreenCapture.CaptureScreenshot(capture);
            }
            yield return null;
        }
        Assert.That(fullAt,Is.GreaterThan(0),"Real entry must render 100% before activation.");
        Assert.That(Time.realtimeSinceStartup-fullAt,Is.GreaterThanOrEqualTo(0.10f),"The full state should remain visible briefly.");
        yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);yield return null;
        var writeDeadline=Time.realtimeSinceStartup+5;
        while(!System.IO.File.Exists(capture)&&Time.realtimeSinceStartup<writeDeadline)yield return null;
        Assert.That(System.IO.File.Exists(capture),Is.True);
        var screenshot=new Texture2D(2,2);screenshot.LoadImage(System.IO.File.ReadAllBytes(capture));
        var logoPixel=screenshot.GetPixel(screenshot.width/2,Mathf.RoundToInt(screenshot.height*0.785f));
        UnityEngine.Object.Destroy(screenshot);
        Assert.That(Mathf.Max(logoPixel.r,logoPixel.g,logoPixel.b),Is.GreaterThan(0.3f),"The actual 100% capture should contain the visible transition, not an unrendered GameView.");
        Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);
        Assert.That(UnityEngine.Object.FindObjectsOfType<MainMenuView>(),Is.Empty);
    }
    [UnityTest] public IEnumerator DestroyingMenuOwnerReleasesRealHeldActivation()
    {
        var beforeNavigation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var app=ClutterHuntApp.Interface;Click(Control("PageContent/HomeContent/PlayButton"));
        Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.True);
        UnityEngine.Object.Destroy(Root.gameObject);yield return null;
        yield return GameplayTestSupport.WaitForLevelReady(1,beforeNavigation);yield return null;
        Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);
        Assert.That(app.GetModel<WalletModel>().Energy.Value,Is.EqualTo(4));
    }
    [UnityTest]
    public IEnumerator InLevelSettingsBlocksBoardSharesPreferencesAndCleansUp()
    {
#if UNITY_EDITOR
        var gameView = UnityEditor.EditorWindow.GetWindow(
            typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
        gameView.Repaint();
#endif
        yield return GameplayTestSupport.LoadLevel(1);
        for (var i = 0; i < 8; i++)
            yield return null;
        var app = ClutterHuntApp.Interface;
        var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var layers = view.transform.Find("Safe Area/Layers");
        Assert.That(layers.Find("HUD/Header/Restart"), Is.Null);
        Assert.That(layers.Find("Popups").childCount, Is.Zero);
        Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
        var popup = UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();
        var rail = popup.transform.Find("PopupContent");
        Assert.That(popup.IsOpen, Is.True);
        Assert.That(layers.Find("HUD/Level Settings").gameObject.activeSelf,Is.False);
        Assert.That(Vector3.Distance(rail.Find("Close").position,layers.Find("HUD/Level Settings").position),Is.LessThan(.1f));
        Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        Assert.That(layers.Find("HUD").GetComponent<CanvasGroup>().interactable, Is.False);
        var exit = rail.Find("Exit");
        Assert.That(exit.GetComponent<Button>(), Is.Not.Null, "Red Exit must open quit confirmation.");
        var y = float.PositiveInfinity;
        foreach (var name in new[] { "Sound", "Haptics", "Music", "Exit", "Close" })
        {
            var button = (RectTransform)rail.Find(name);
            Assert.That(button.localPosition.y, Is.LessThan(y));
            y = button.localPosition.y;
            var corners = new Vector3[4];
            button.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(null, corner);
                Assert.That(point.x, Is.InRange(0f, (float)Screen.width), name);
                Assert.That(point.y, Is.InRange(name=="Close"?-16f:0f, (float)Screen.height), name);
            }
        }
        var exitPoint = RectTransformUtility.WorldToScreenPoint(null, exit.position);
        var pointer = new PointerEventData(EventSystem.current) { position = exitPoint };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.That(hits[0].gameObject, Is.SameAs(exit.gameObject));
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        Assert.That(popup.IsOpen, Is.False);
        var quit = layers.Find("Popups/LevelQuitPopup(Clone)");
        Assert.That(quit, Is.Not.Null);
        Assert.That(quit.gameObject.activeSelf, Is.True);
        Assert.That(quit.Find("PopupContent/TitleBar/Title").GetComponent<Text>().text, Is.EqualTo("Are You Sure?"));
        yield return null;
        Click(quit.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
        Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts, Is.True);
        Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
        var folder = Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(folder))
        {
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "Level-Settings-Preview.png"));
            for (var i = 0; i < 12; i++)
                yield return null;
        }
        Click(rail.Find("Music"));
        Assert.That(app.GetModel<UserSettingsModel>().Music.Value, Is.False);
        Assert.That(rail.Find("Music/Off").gameObject.activeInHierarchy, Is.True);
        Click(rail.Find("Close"));yield return new WaitForSecondsRealtime(.52f);
        yield return null;
        Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts, Is.True);
        Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
        Assert.That(UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>(), Is.SameAs(popup));
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        Assert.That(app.GetModel<MenuModel>().SettingsOpen.Value, Is.False);
        Assert.That(app.GetUtility<GameFoundation.UI.UiPopupRouter>().ActiveView, Is.Null);
        Click(Control("SettingsButton"));
        yield return null;
        var menuSettings = UnityEngine.Object.FindObjectOfType<SettingsPopupView>();
        Assert.That(menuSettings.transform.Find("PopupContent/Inset/Music/Off").gameObject.activeInHierarchy, Is.True);
    }
    [UnityTest]
    public IEnumerator QuitConfirmationCancelKeepsRoundAndConfirmedQuitReturnsHomeFree()
    {
        yield return GameplayTestSupport.LoadLevel(1);for(var i=0;i<10;i++)yield return null;
        var app=ClutterHuntApp.Interface;var wallet=app.GetModel<WalletModel>();wallet.Energy.Value=3;
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var model=app.GetModel<LevelModel>();
        var remaining=model.RemainingCount;var stash=model.Stash.Count;
        Click(view.transform.Find("Safe Area/Layers/HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
        var rail=UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();
        Click(rail.transform.Find("PopupContent/Exit"));yield return null;
        var quit=UnityEngine.Object.FindObjectOfType<LevelQuitPopupView>();
        Assert.That(quit.IsOpen,Is.True);Assert.That(app.GetModel<MenuModel>().LevelQuitOpen.Value,Is.True);
        Click(quit.transform.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
        Assert.That(model.RemainingCount,Is.EqualTo(remaining));Assert.That(model.Stash.Count,Is.EqualTo(stash));
        Assert.That(wallet.Energy.Value,Is.EqualTo(3));Assert.That(app.GetModel<MenuModel>().LevelQuitOpen.Value,Is.False);
        Click(view.transform.Find("Safe Area/Layers/HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
        Click(rail.transform.Find("PopupContent/Exit"));yield return null;
        Click(quit.transform.Find("PopupContent/Quit"));
        quit.transform.Find("PopupContent/Quit").GetComponent<Button>().onClick.Invoke();
        Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.True);Assert.That(wallet.Energy.Value,Is.EqualTo(3));
        yield return WaitForScene("MainMenu");yield return null;
        Assert.That(wallet.Energy.Value,Is.EqualTo(3));Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False);
        Assert.That(app.GetModel<MenuModel>().LevelQuitOpen.Value,Is.False);
        Assert.That(UnityEngine.Object.FindObjectsOfType<LevelQuitPopupView>(),Is.Empty);
        Assert.That(app.GetUtility<GameFoundation.UI.UiPopupRouter>().ActiveView,Is.Null);
    }
    [UnityTest]
    public IEnumerator QuitResourceFailurePreservesRailAndRetryReusesPopupAndComposesLoading()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var f=0;f<10;f++)yield return null;
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var app=ClutterHuntApp.Interface;
        var menu=app.GetModel<MenuModel>();var model=app.GetModel<LevelModel>();var remaining=model.RemainingCount;
        var layers=view.transform.Find("Safe Area/Layers");var key=typeof(FirstLevelView).GetField("levelQuitResource",BindingFlags.Instance|BindingFlags.NonPublic);
        var hostField=typeof(FirstLevelView).GetField("popups",BindingFlags.Instance|BindingFlags.NonPublic);var host=hostField.GetValue(view);
        Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);
        var rail=UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();var exit=rail.transform.Find("PopupContent/Exit");
        foreach(var resource in new[]{"Prefabs/UI/Popups/MissingLevelQuit",LevelSettingsPopupView.ResourceKey})
        {
            key.SetValue(view,resource);LogAssert.Expect(LogType.Warning,"Missing or invalid level quit popup: "+resource);
            Click(exit);yield return null;Assert.That(rail.IsOpen,Is.True);Assert.That(menu.SettingsOpen.Value,Is.True);
            Assert.That(menu.LevelQuitOpen.Value,Is.False);Assert.That(layers.Find("Popups").childCount,Is.EqualTo(1));
            Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().interactable,Is.False);
        }
        key.SetValue(view,LevelQuitPopupView.ResourceKey);hostField.SetValue(view,null);
        LogAssert.Expect(LogType.Warning,"Level quit popup host is missing.");Click(exit);yield return null;
        Assert.That(rail.IsOpen,Is.True);Assert.That(menu.LevelQuitOpen.Value,Is.False);hostField.SetValue(view,host);
        Click(exit);yield return null;var quit=UnityEngine.Object.FindObjectOfType<LevelQuitPopupView>();
        var id=quit.GetInstanceID();Assert.That(menu.SettingsOpen.Value,Is.False);Assert.That(menu.LevelQuitOpen.Value,Is.True);
        var music=app.GetModel<UserSettingsModel>().Music.Value;rail.transform.Find("PopupContent/Music").GetComponent<Button>().onClick.Invoke();
        Assert.That(app.GetModel<UserSettingsModel>().Music.Value,Is.EqualTo(music));
        menu.Loading.Value=true;
        quit.transform.Find("PopupContent/Close").GetComponent<Button>().onClick.Invoke();
        quit.transform.Find("PopupContent/Quit").GetComponent<Button>().onClick.Invoke();
        typeof(FirstLevelView).GetMethod("CancelLevelQuit",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
        Assert.That(quit.IsOpen,Is.True);Assert.That(menu.LevelQuitOpen.Value,Is.True);
        Assert.That(layers.Find("Popups").GetComponent<CanvasGroup>().interactable,Is.False);
        quit.Close();yield return new WaitForSecondsRealtime(.18f);yield return null;
        Assert.That(menu.LevelQuitOpen.Value,Is.False);Assert.That(view.transform.Find("Pages").GetComponent<CanvasGroup>().interactable,Is.False);
        menu.Loading.Value=false;Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);Click(exit);yield return null;
        Assert.That(UnityEngine.Object.FindObjectOfType<LevelQuitPopupView>().GetInstanceID(),Is.EqualTo(id));
        Assert.That(view.GetComponentsInChildren<LevelQuitPopupView>(true).Length,Is.EqualTo(1));
        typeof(FirstLevelView).GetMethod("CancelLevelQuit",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);yield return new WaitForSecondsRealtime(.18f);
        Assert.That(quit.IsOpen,Is.False);Assert.That(model.RemainingCount,Is.EqualTo(remaining));
        Click(layers.Find("HUD/Level Settings"));yield return new WaitForSecondsRealtime(.76f);Click(exit);yield return null;
        var instance=quit.gameObject;yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
        Assert.That(instance==null,Is.True);Assert.That(menu.LevelQuitOpen.Value||menu.SettingsOpen.Value,Is.False);
        Assert.That(app.GetUtility<GameFoundation.UI.UiPopupRouter>().ActiveView,Is.Null);
    }
    [UnityTest]
    public IEnumerator LevelsOneThroughSevenOmitHeaderAndUseCompactStorage()
    {
#if UNITY_EDITOR
        var gameView = UnityEditor.EditorWindow.GetWindow(
            typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
        gameView.Repaint();
#endif
        foreach (var level in new[] { 1, 2, 3, 4, 5, 6, 7 })
        {
            yield return GameplayTestSupport.LoadLevel(level);
            for (var frame = 0; frame < 8; frame++)
                yield return null;
            var view = UnityEngine.Object.FindObjectOfType<FirstLevelView>();
            var hud = view.transform.Find("Safe Area/Layers/HUD");
            Assert.That(hud.Find("Header"), Is.Null, "Level "+level+" must omit the top bar.");
            Assert.That(hud.Find("Locked Order"),Is.Null);
            foreach(var name in new[]{"Order 1","Order 2","Order 3"})
                Assert.That(hud.Find(name).gameObject.activeInHierarchy,Is.True);
            var tray=(RectTransform)hud.Find("Stash Tray");
            Assert.That(tray.anchoredPosition.y,Is.LessThan(0));
            Assert.That(tray.Find("Slot 1/Stored Item"),Is.Not.Null);
            Assert.That(tray.Find("Slot 7/Stored Item"),Is.Not.Null);
            Assert.That(hud.Find("Tool Navigation"),Is.Not.Null);

            Click(hud.Find("Level Settings"));yield return new WaitForSecondsRealtime(.76f);
            var settings=UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();
            Assert.That(settings.IsOpen,Is.True,"Level "+level);
            Click(settings.transform.Find("PopupContent/Exit"));yield return null;
            var quit=UnityEngine.Object.FindObjectOfType<LevelQuitPopupView>();
            Assert.That(quit.IsOpen,Is.True,"Quit confirmation on level "+level);
            Click(quit.transform.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;
            Assert.That(settings.IsOpen,Is.False);
            if (level == 1 || level == 2 || level == 7)
            {
                var folder = Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR");
                if (!string.IsNullOrEmpty(folder))
                {
                    yield return new WaitForSecondsRealtime(2.8f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "Level"+level.ToString("00")+"-Hud.png"));
                    for (var frame = 0; frame < 12; frame++)
                        yield return null;
                }
            }
        }
    }
    private static IEnumerator WaitForScene(string scene)
    {
        Assert.That(scene,Is.EqualTo("MainMenu"),"Level navigation waits must use explicit generation/identity.");
        yield return GameplayTestSupport.WaitForMenuReady();
    }
    [UnityTest] public IEnumerator CurrencyGroupsFollowTabsAndRestoreCurrentValuesWithoutDuplicateControls()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
        var coins=Control("WalletHud/Coins");var energy=Control("WalletHud/Energy");var coinId=coins.GetInstanceID();var energyId=energy.GetInstanceID();
        var app=ClutterHuntApp.Interface;var wallet=app.GetModel<WalletModel>();
        foreach(var name in new[]{"Home","Rank","Team","Levels","Shop","Rank","Home"})
        {
            Click(Control("Navigation/"+name+"Tab"));yield return new WaitForSecondsRealtime(.3f);
            var showCoins=name=="Home"||name=="Shop";var showEnergy=name=="Home";
            Assert.That(coins.gameObject.activeInHierarchy,Is.EqualTo(showCoins),name+" Coins");
            Assert.That(energy.gameObject.activeInHierarchy,Is.EqualTo(showEnergy),name+" Energy");
            foreach(var group in new[]{coins,energy})
            {
                if(group.gameObject.activeInHierarchy)continue;
                var button=group.Find("Add");var rect=(RectTransform)button;var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                Assert.That(hits.Exists(h=>h.gameObject.transform==group||h.gameObject.transform.IsChildOf(group)),Is.False,"Hidden wallet must not raycast.");
                var balance=wallet.Coins.Value;var count=wallet.Energy.Value;button.GetComponent<Button>().onClick.Invoke();
                Assert.That(wallet.Coins.Value,Is.EqualTo(balance),name+" hidden coin callback");Assert.That(wallet.Energy.Value,Is.EqualTo(count),name+" hidden energy callback");
            }
            if(name=="Shop"){var before=wallet.Coins.Value;Click(coins.Find("Add"));Assert.That(wallet.Coins.Value,Is.EqualTo(before));}
            if(name=="Rank")app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Coins));
            Assert.That(coins.GetInstanceID(),Is.EqualTo(coinId));Assert.That(energy.GetInstanceID(),Is.EqualTo(energyId));
        }
        Assert.That(Control("WalletHud/Coins/AmountPanel/Balance").GetComponent<Text>().text,Is.EqualTo(wallet.Coins.Value.ToString()));
        var current=wallet.Coins.Value;Click(coins.Find("Add"));Assert.That(wallet.Coins.Value,Is.EqualTo(current));
        foreach(var name in new[]{"Rank","Shop"})
        {
            Click(Control("Navigation/"+name+"Tab"));yield return null;yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
            Assert.That(Control("WalletHud/Coins").gameObject.activeInHierarchy,Is.EqualTo(name=="Shop"),"Initial "+name);
            Assert.That(Control("WalletHud/Energy").gameObject.activeInHierarchy,Is.False,"Initial "+name);
        }
    }
    [UnityTest] public IEnumerator PopupMotionCaptureAndMenuButtonCoverage()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var i=0;i<10;i++)yield return null;
        Click(Control("SettingsButton"));yield return null;
        var popup=UnityEngine.Object.FindObjectOfType<SettingsPopupView>();var motion=popup.GetComponent<UiPopupMotion>();
        Assert.That(motion,Is.Not.Null);
        var navigation=Control("Navigation");
        foreach(var button in Root.GetComponentsInChildren<Button>(true))
        {
            if(button.transform.IsChildOf(navigation))Assert.That(button.GetComponents<UiButtonPress>(),Is.Empty,button.name);
            else if(button.name!="DimBackground"&&button.name!="Backdrop")Assert.That(button.GetComponents<UiButtonPress>(),Has.Length.EqualTo(1),button.name);
        }
        var folder="/private/tmp/clutter-ui-motion";System.IO.Directory.CreateDirectory(folder);
        var log=new System.Text.StringBuilder("frame,phase,time,scale,opacity\n");var start=Time.unscaledTime;
        for(var i=0;i<12;i++)
        {
            if(i==7){Click(popup.transform.Find("PopupContent/Close"));Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.True);}
            log.AppendLine(i+","+(i<7?"open":"close")+","+(Time.unscaledTime-start)+","+motion.ScaleFactor+","+motion.Opacity);
            ScreenCapture.CaptureScreenshot(folder+"/frame-"+i.ToString("00")+".png");
            yield return new WaitForSecondsRealtime(.05f);
        }
        for(var i=0;i<15;i++)yield return null;System.IO.File.WriteAllText(folder+"/samples.csv",log.ToString());
        Assert.That(popup.gameObject.activeSelf,Is.False);Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.False);
    }

    private static void Click(Transform control)
    {
        Assert.That(control,Is.Not.Null);Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)control;
        var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var data=new PointerEventData(EventSystem.current){position=point};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Assert.That(hits,Is.Not.Empty,control.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(control.gameObject),control.name);
    }
}
