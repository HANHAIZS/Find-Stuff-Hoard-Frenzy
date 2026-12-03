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
public sealed class ShopPurchasePopupPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown(){var s=SceneManager.GetActiveScene();var clean=SceneManager.CreateScene("ShopPopupCleanup");SceneManager.SetActiveScene(clean);if(s.IsValid()&&s.isLoaded)yield return SceneManager.UnloadSceneAsync(s);App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Safe=>Root.Find("Content/Layers/Pages/SafeArea");
    private static Transform Popup=>Root.Find("Content/Layers/Popups").Find("ShopPurchasePopup(Clone)");
    private static void Click(Transform t){var r=(RectTransform)t;var p=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};var h=new List<RaycastResult>();EventSystem.current.RaycastAll(p,h);Assert.That(h.Count,Is.GreaterThan(0));ExecuteEvents.ExecuteHierarchy(h[0].gameObject,p,ExecuteEvents.pointerClickHandler);}
    [UnityTest]public IEnumerator OnlyShopPurchaseShowsModalAndContinueRestoresShop()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
        Assert.That(Popup,Is.Null,"No purchase popup at startup.");
        var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();var balance=wallet.Coins.Value;
        Click(Safe.Find("WalletHud/Coins/Add"));Assert.That(Popup,Is.Null);Assert.That(wallet.Coins.Value,Is.EqualTo(balance));Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Shop));
        Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.4f);
        var scroll=Safe.Find("PageContent/ShopContent").GetComponentInChildren<ScrollRect>();
        Click(scroll.content.Find("CoinOffers/Cards/Offer1000/PriceButton"));yield return null;
        Assert.That(Popup,Is.Not.Null,"Only Shop purchase should open the requested modal.");Assert.That(Popup.gameObject.activeInHierarchy,Is.True);
        var content=Popup.Find("PopupContent");Assert.That(content.Find("TitleBar/Title").GetComponent<Text>().text,Is.EqualTo("Setting"));
        Assert.That(content.Find("Inset/Message").GetComponent<Text>().text,Is.EqualTo("Purchase failed!"));
        Assert.That(content.Find("Continue/Caption").GetComponent<Text>().text,Is.EqualTo("Continue"));
        var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();
        Click(Safe.Find("Navigation/HomeTab"));Assert.That(menu.Selected.Value,Is.EqualTo(MenuTab.Shop));
        Safe.Find("Navigation/HomeTab").GetComponent<Button>().onClick.Invoke();Assert.That(menu.Selected.Value,Is.EqualTo(MenuTab.Shop));
        Safe.Find("WalletHud/Coins/Add").GetComponent<Button>().onClick.Invoke();Assert.That(wallet.Coins.Value,Is.EqualTo(balance));
        Click(content.Find("Continue"));yield return new WaitForSecondsRealtime(.18f);yield return null;Assert.That(Popup.gameObject.activeSelf,Is.False);
        var id=Popup.GetInstanceID();Click(scroll.content.Find("CoinOffers/Cards/Offer1000/PriceButton"));yield return null;Assert.That(Popup.GetInstanceID(),Is.EqualTo(id));
        Click(Popup.Find("PopupContent/Close"));yield return new WaitForSecondsRealtime(.18f);yield return null;Assert.That(Popup.gameObject.activeSelf,Is.False);
        Click(Safe.Find("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);Assert.That(menu.Selected.Value,Is.EqualTo(MenuTab.Home));
    }
    [UnityTest]public IEnumerator MissingResourcesRetryAndTeardownReleasesOnlyOwnedGate()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
        Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.4f);
        var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();
        var resource=typeof(MainMenuView).GetField("shopPurchasePopupResource",BindingFlags.Instance|BindingFlags.NonPublic);
        var hostField=typeof(MainMenuView).GetField("popupHost",BindingFlags.Instance|BindingFlags.NonPublic);
        var host=hostField.GetValue(view);
        var scroll=Safe.Find("PageContent/ShopContent").GetComponentInChildren<ScrollRect>();
        var purchase=scroll.content.Find("CoinOffers/Cards/Offer1000/PriceButton");
        var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();
        foreach(var key in new[]{"Prefabs/UI/Popups/MissingPurchasePopup",SettingsPopupView.ResourceKey})
        {
            resource.SetValue(view,key);
            LogAssert.Expect(LogType.Warning,"Shop purchase resource is unavailable: "+key);
            Click(purchase);yield return null;
            Assert.That(Popup,Is.Null);Assert.That(menu.ShopPurchaseOpen.Value,Is.False);
            Assert.That(Safe.parent.GetComponent<CanvasGroup>().interactable,Is.True);
            Assert.That(menu.Selected.Value,Is.EqualTo(MenuTab.Shop));
        }
        resource.SetValue(view,ShopPurchasePopupView.ResourceKey);hostField.SetValue(view,null);
        LogAssert.Expect(LogType.Warning,"Shop purchase popup host is missing.");Click(purchase);yield return null;
        Assert.That(Popup,Is.Null);Assert.That(menu.ShopPurchaseOpen.Value,Is.False);hostField.SetValue(view,host);
        Click(purchase);yield return null;Assert.That(menu.ShopPurchaseOpen.Value,Is.True);
        var instance=Popup.gameObject;var id=instance.GetInstanceID();
        purchase.GetComponent<Button>().onClick.Invoke();purchase.GetComponent<Button>().onClick.Invoke();
        Assert.That(Popup.gameObject.GetInstanceID(),Is.EqualTo(id));Assert.That(Root.GetComponentsInChildren<ShopPurchasePopupView>(true).Length,Is.EqualTo(1));
        menu.Loading.Value=true;
        Popup.Find("PopupContent/Continue").GetComponent<Button>().onClick.Invoke();Assert.That(menu.ShopPurchaseOpen.Value,Is.True,"Loading blocks stale confirmation callbacks.");
        Popup.GetComponent<ShopPurchasePopupView>().Close();yield return new WaitForSecondsRealtime(.18f);
        Assert.That(menu.ShopPurchaseOpen.Value,Is.False);Assert.That(Safe.parent.GetComponent<CanvasGroup>().interactable,Is.False,"Closing purchase must not release loading.");
        menu.Loading.Value=false;Click(purchase);yield return null;
        var router=ClutterHuntApp.Interface.GetUtility<GameFoundation.UI.UiPopupRouter>();
        Assert.That(router.ActiveView,Is.SameAs(Popup.GetComponent<ShopPurchasePopupView>()));
        yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
        Assert.That(instance==null,Is.True);Assert.That(menu.ShopPurchaseOpen.Value,Is.False);Assert.That(router.ActiveView,Is.Null);Assert.That(Popup,Is.Null);
    }
    [UnityTest]public IEnumerator PortraitPresentationFitsAndDismissPreservesScroll()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Shop purchase popup verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
                Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.4f);
                var scroll=Safe.Find("PageContent/ShopContent").GetComponentInChildren<ScrollRect>();
                scroll.verticalNormalizedPosition=0;yield return null;Canvas.ForceUpdateCanvases();
                var position=scroll.content.anchoredPosition;
                Click(scroll.content.Find("CoinOffers/Cards/Offer100000/PriceButton"));yield return null;Canvas.ForceUpdateCanvases();
                var content=Popup.Find("PopupContent");
                Assert.That(Popup.GetComponentsInChildren<Canvas>(true),Is.Empty,"Reuse the menu Canvas and popup sorting.");
                Assert.That(content.Find("Inset/Error").GetComponent<Image>().sprite.name,Is.EqualTo("Error"));
                Assert.That(content.Find("Continue").GetComponent<Image>().sprite.name,Is.EqualTo("ContinueButton"));
                foreach(var rect in new[]{(RectTransform)content,(RectTransform)content.Find("TitleBar"),(RectTransform)content.Find("Close"),(RectTransform)content.Find("Continue")})
                {
                    var corners=new Vector3[4];rect.GetWorldCorners(corners);
                    foreach(var corner in corners){var pt=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(pt.x,Is.InRange(0f,(float)Screen.width));Assert.That(pt.y,Is.InRange(0f,(float)Screen.height));}
                }
                foreach(var text in content.GetComponentsInChildren<Text>()){Assert.That(text.font.name,Does.Contain("Mikado"));Assert.That(text.cachedTextGenerator.vertexCount,Is.GreaterThan(0),text.text);}
                System.IO.Directory.CreateDirectory("/private/tmp/clutter-shop-popup");
                var file="/private/tmp/clutter-shop-popup/PurchasePopup-"+viewport.x+"x"+viewport.y+".png";
                ScreenCapture.CaptureScreenshot(file);for(var f=0;f<15;f++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                Click(content.Find("Continue"));yield return new WaitForSecondsRealtime(.18f);yield return null;
                Assert.That(Vector2.Distance(scroll.content.anchoredPosition,position),Is.LessThan(.01f));
                Assert.That(Popup.gameObject.activeSelf,Is.False);
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }

}
#endif
