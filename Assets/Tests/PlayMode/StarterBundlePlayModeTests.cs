#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class StarterBundlePlayModeTests
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("StarterTestCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Safe=>Root.Find("Content/Layers/Pages/SafeArea");
    private static void Click(Transform t)
    {
        var r=(RectTransform)t;var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits.Count,Is.GreaterThan(0),t.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerDownHandler);ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerUpHandler);ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerClickHandler);
    }
    private static Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);}
    [UnityTest]public IEnumerator BundleAndAllCoinProductsAreReachableAboveNavigation()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Starter Bundle verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
                Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.5f);Canvas.ForceUpdateCanvases();
                var scroll=Safe.Find("PageContent/ShopContent").GetComponentInChildren<ScrollRect>();
                Assert.That(scroll,Is.Not.Null,"Starter Bundle and original products must be reachable by scrolling.");
                Assert.That(scroll.horizontal,Is.False);Assert.That(scroll.vertical,Is.True);
                var bundle=scroll.content.Find("StarterBundle");Assert.That(bundle,Is.Not.Null);
                Assert.That(bundle.Find("Header/Title").GetComponent<Text>().text,Is.EqualTo("Special Offers"));
                var card=bundle.Find("Card");
                Assert.That(card.Find("Title").GetComponent<Text>().text,Is.EqualTo("Starter Bundle"));
                Assert.That(card.Find("Coins/Quantity").GetComponent<Text>().text,Is.EqualTo("4000"));
                Assert.That(card.Find("PriceButton/Price").GetComponent<Text>().text,Is.EqualTo("$7.99"));
                Assert.That(card.Find("DiscountBadge/Label").GetComponent<Text>().text,Is.EqualTo("80%\nOFF"));
                var tools=card.Find("ToolsInset");Assert.That(tools.childCount,Is.EqualTo(4));
                foreach(Transform tool in tools){Assert.That(tool.Find("Quantity").GetComponent<Text>().text,Is.EqualTo("×2"));Assert.That(tool.GetComponent<Image>().sprite,Is.Not.Null);}
                Assert.That(card.Find("EnergyInset/InfiniteEnergy/Duration").GetComponent<Text>().text,Is.EqualTo("15m"));
                Assert.That(Bounds((RectTransform)tools).xMax,Is.LessThan(Bounds((RectTransform)card.Find("EnergyInset")).xMin));
                var coinOffers=scroll.content.Find("CoinOffers");Assert.That(coinOffers.Find("Cards").childCount,Is.EqualTo(6));
                Assert.That(Bounds((RectTransform)card).yMin,Is.GreaterThan(Bounds((RectTransform)coinOffers.Find("Header")).yMax));
                var bounds=Bounds((RectTransform)card);var clip=Bounds(scroll.viewport);
                Assert.That(bounds.yMin,Is.GreaterThan(clip.yMin));Assert.That(bounds.yMax,Is.LessThan(clip.yMax));
                Assert.That(clip.yMin,Is.GreaterThan(Bounds((RectTransform)Safe.Find("Navigation")).yMax));
                foreach(var text in bundle.GetComponentsInChildren<Text>()){Assert.That(text.font.name,Does.Contain("Mikado"));Assert.That(text.cachedTextGenerator.vertexCount,Is.GreaterThan(0),text.text);}
                Directory.CreateDirectory("/private/tmp/clutter-shop-starter");
                var file="/private/tmp/clutter-shop-starter/Starter-"+viewport.x+"x"+viewport.y+".png";ScreenCapture.CaptureScreenshot(file);for(var f=0;f<15;f++)yield return null;Assert.That(File.Exists(file),Is.True);
                var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();var balance=wallet.Coins.Value;var button=card.Find("PriceButton").GetComponent<Button>();
                Click(button.transform);yield return null;var purchase=UnityEngine.Object.FindObjectOfType<ShopPurchasePopupView>();Assert.That(purchase.IsOpen,Is.True);Assert.That(wallet.Coins.Value,Is.EqualTo(balance));Click(purchase.transform.Find("PopupContent/Continue"));yield return new WaitForSecondsRealtime(.18f);yield return null;var notice=Root.Find("Content/Layers/Toasts/Notice");notice.gameObject.SetActive(false);
                var model=ClutterHuntApp.Interface.GetModel<MenuModel>();model.Loading.Value=true;button.onClick.Invoke();Assert.That(notice.gameObject.activeSelf,Is.False);model.Loading.Value=false;
                var id=button.GetInstanceID();Click(Safe.Find("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);button.onClick.Invoke();Assert.That(notice.gameObject.activeSelf,Is.False);
                Click(Safe.Find("SettingsButton"));yield return null;button.onClick.Invoke();Assert.That(notice.gameObject.activeSelf,Is.False);UnityEngine.Object.FindObjectOfType<SettingsPopupView>().Close();yield return new WaitForSecondsRealtime(.18f);
                Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.3f);Assert.That(button.GetInstanceID(),Is.EqualTo(id));
                scroll.verticalNormalizedPosition=0;yield return null;Canvas.ForceUpdateCanvases();
                var last=coinOffers.Find("Cards/Offer100000/PriceButton");bounds=Bounds((RectTransform)last);clip=Bounds(scroll.viewport);
                Assert.That(bounds.yMin,Is.GreaterThanOrEqualTo(clip.yMin-1));Assert.That(bounds.yMax,Is.LessThanOrEqualTo(clip.yMax+1));
                Click(last);yield return null;Assert.That(purchase.IsOpen,Is.True);Assert.That(wallet.Coins.Value,Is.EqualTo(balance));Click(purchase.transform.Find("PopupContent/Continue"));yield return new WaitForSecondsRealtime(.18f);yield return null;
                notice.gameObject.SetActive(false);ScreenCapture.CaptureScreenshot("/private/tmp/clutter-shop-starter/Coins-"+viewport.x+"x"+viewport.y+".png");for(var f=0;f<15;f++)yield return null;
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
