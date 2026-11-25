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
public sealed class SmallBundlePlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Safe=>Root.Find("Content/Layers/Pages/SafeArea");
    private static ScrollRect Scroll=>Safe.Find("PageContent/ShopContent/ShopScroll").GetComponent<ScrollRect>();
    private static Transform Card=>Scroll.content.Find("Bundles/SmallBundle");
    private static Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);}
    private static void Click(Transform t)
    {
        Canvas.ForceUpdateCanvases();var r=(RectTransform)t;var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits,Is.Not.Empty,t.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerClickHandler);
    }
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){var scene=SceneManager.GetActiveScene();var temp=SceneManager.CreateScene("SmallBundle Cleanup");SceneManager.SetActiveScene(temp);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static IEnumerator Ready(){yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.6f);Assert.That(Card,Is.Not.Null,"Small Bundle must be authored beneath the purple Bundles header.");}
    private static void RevealSmall()
    {
        Scroll.StopMovement();Scroll.content.anchoredPosition=new Vector2(0,490*Scroll.content.localScale.y);Canvas.ForceUpdateCanvases();
    }
    [UnityTest]public IEnumerator SuppliedSmallBundleHasExactContentsAndUsesExistingPurchasePopup()
    {
        yield return Ready();RevealSmall();yield return null;var card=Card;
        Assert.That(Scroll.content.Find("Bundles/Header/Title").GetComponent<Text>().text,Is.EqualTo("Bundles"));
        Assert.That(card.Find("Title").GetComponent<Text>().text,Is.EqualTo("Small Bundle"));
        Assert.That(card.Find("Coins/Quantity").GetComponent<Text>().text,Is.EqualTo("2000"));
        Assert.That(card.Find("PriceButton/Price").GetComponent<Text>().text,Is.EqualTo("$4.99"));
        Assert.That(card.Find("EnergyInset/InfiniteEnergy/Duration").GetComponent<Text>().text,Is.EqualTo("1h"));
        var inset=card.Find("ToolsInset");Assert.That(inset.childCount,Is.EqualTo(4));foreach(Transform tool in inset)Assert.That(tool.Find("Quantity").GetComponent<Text>().text,Is.EqualTo("×1"));
        foreach(var name in new[]{"Fan","Arrows","Freeze","Magnet"})Assert.That(inset.Find(name).GetComponent<Image>().sprite,Is.Not.Null);
        Assert.That(UnityEditor.AssetDatabase.GetAssetPath(card.GetComponent<Image>().sprite),Is.EqualTo("Assets/Sprites/UI/MainMenu/Shop/Bundles/Background.png"));
        Assert.That(UnityEditor.AssetDatabase.GetAssetPath(card.Find("Coins").GetComponent<Image>().sprite),Is.EqualTo("Assets/Sprites/UI/MainMenu/Shop/Bundles/Coins.png"));
        Assert.That(card.Find("DiscountBadge"),Is.Null);Assert.That(Scroll.content.Find("StarterBundle/Card/Coins/Quantity").GetComponent<Text>().text,Is.EqualTo("4000"));
        foreach(var text in card.GetComponentsInChildren<Text>()){Assert.That(text.font.name,Does.Contain("Mikado"));Assert.That(text.cachedTextGenerator.vertexCount,Is.GreaterThan(0),text.text);}
        var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();var coins=wallet.Coins.Value;var energy=wallet.Energy.Value;var id=card.GetInstanceID();
        Click(card.Find("PriceButton"));yield return new WaitForSecondsRealtime(.4f);var popup=UnityEngine.Object.FindObjectOfType<ShopPurchasePopupView>();Assert.That(popup,Is.Not.Null);Assert.That(popup.IsOpen,Is.True);
        Assert.That(wallet.Coins.Value,Is.EqualTo(coins));Assert.That(wallet.Energy.Value,Is.EqualTo(energy));Click(popup.transform.Find("PopupContent/Continue"));yield return new WaitForSecondsRealtime(.3f);
        Click(Safe.Find("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);card.Find("PriceButton").GetComponent<Button>().onClick.Invoke();Assert.That(popup.IsOpen,Is.False);
        Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.3f);Assert.That(Card.GetInstanceID(),Is.EqualTo(id));
        Assert.That(Root.GetComponentsInChildren<Canvas>(true).Length,Is.EqualTo(1));
    }
    [UnityTest]public IEnumerator ThreePortraitLayoutsScrollToBundleAndLastCoinAboveNavigation()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var dir="/private/tmp/shop-small-bundle/runtime";System.IO.Directory.CreateDirectory(dir);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920),new Vector2Int(1170,2532)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Small Bundle verification");group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();yield return Ready();RevealSmall();yield return null;
                var clip=Bounds(Scroll.viewport);var card=Bounds((RectTransform)Card);Assert.That(card.xMin,Is.GreaterThanOrEqualTo(clip.xMin));Assert.That(card.xMax,Is.LessThanOrEqualTo(clip.xMax));Assert.That(card.yMin,Is.GreaterThanOrEqualTo(clip.yMin));Assert.That(card.yMax,Is.LessThanOrEqualTo(clip.yMax));
                Assert.That(clip.yMin,Is.GreaterThan(Bounds((RectTransform)Safe.Find("Navigation")).yMax));
                Assert.That(Bounds((RectTransform)Card.Find("ToolsInset")).xMax,Is.LessThan(Bounds((RectTransform)Card.Find("EnergyInset")).xMin));
                var file=dir+"/small-"+viewport.x+"x"+viewport.y+".png";if(System.IO.File.Exists(file))System.IO.File.Delete(file);ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;
                Scroll.verticalNormalizedPosition=0;yield return null;Canvas.ForceUpdateCanvases();var coins=Scroll.content.Find("CoinOffers");Assert.That(coins.Find("Cards").childCount,Is.EqualTo(6));var last=Bounds((RectTransform)coins.Find("Cards/Offer100000/PriceButton"));Assert.That(last.yMin,Is.GreaterThanOrEqualTo(clip.yMin-1));Assert.That(last.yMax,Is.LessThanOrEqualTo(clip.yMax+1));
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
