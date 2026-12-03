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
public sealed class ShopCoinsPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("ShopTestCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Control(string path)=>Root.Find("Content/Layers/Pages/SafeArea/"+path);
    private static void Click(Transform t)
    {
        Assert.That(t,Is.Not.Null);var r=(RectTransform)t;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Assert.That(hits.Count,Is.GreaterThan(0),t.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    [UnityTest]public IEnumerator OffersFitAndPointerFeedbackPreservesWalletAndInputGates()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var quantities=new[]{"1000","5000","10000","25000","50000","100000"};var prices=new[]{"$1.99","$8.99","$16.99","$34.99","$64.99","$99.99"};
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Shop verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
                Click(Control("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();
                var shop=Control("PageContent/ShopContent");var scroll=shop.GetComponentInChildren<ScrollRect>();
                Assert.That(scroll.content.Find("StarterBundle").gameObject.activeSelf,Is.False,"Special Offers must be hidden.");
                Assert.That(scroll.content.Find("Bundles").gameObject.activeSelf,Is.False,"Bundles must be hidden.");
                Assert.That(scroll.content.Find("CoinOffers").GetComponent<RectTransform>().anchoredPosition,Is.EqualTo(Vector2.zero),"Coins should start at the top without a bundle gap.");
                Assert.That(scroll.content.rect.height,Is.EqualTo(780));
                scroll.verticalNormalizedPosition=0;yield return null;Canvas.ForceUpdateCanvases();
                var cards=scroll.content.Find("CoinOffers/Cards");
                Assert.That(cards,Is.Not.Null,"SHOP must replace its empty shell with coin cards.");Assert.That(cards.childCount,Is.EqualTo(6));
                Assert.That(scroll.content.Find("CoinOffers/Header/Title").GetComponent<Text>().text,Is.EqualTo("COINS"));
                var buttons=cards.GetComponentsInChildren<Button>();Assert.That(buttons.Length,Is.EqualTo(6));
                for(var i=0;i<6;i++)
                {
                    var card=cards.GetChild(i);Assert.That(card.Find("Quantity").GetComponent<Text>().text,Is.EqualTo(quantities[i]));
                    Assert.That(card.Find("PriceButton/Price").GetComponent<Text>().text,Is.EqualTo(prices[i]));
                    Assert.That(card.Find("Coins").GetComponent<Image>().sprite.name,Is.EqualTo("Coin"+quantities[i]));
                    var corners=new Vector3[4];((RectTransform)card).GetWorldCorners(corners);
                    foreach(var corner in corners){var pt=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(pt.x,Is.InRange(0f,Screen.width));Assert.That(pt.y,Is.InRange(Screen.height*.12f,Screen.height*.80f));}
                    foreach(var text in card.GetComponentsInChildren<Text>()){Assert.That(text.font.name,Does.Contain("Mikado"));Assert.That(text.cachedTextGenerator.vertexCount,Is.GreaterThan(0),text.text);}
                }
                var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Application.temporaryCachePath;Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"SHOP-"+viewport.x+"x"+viewport.y+".png");ScreenCapture.CaptureScreenshot(file);for(var f=0;f<20;f++)yield return null;Assert.That(File.Exists(file),Is.True);
                var pressed=buttons[0];var pressedRect=(RectTransform)pressed.transform;
                var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,pressedRect.TransformPoint(pressedRect.rect.center))};
                ExecuteEvents.Execute(pressed.gameObject,pointer,ExecuteEvents.pointerDownHandler);
                yield return new WaitForSecondsRealtime(.12f);
                var tint=pressed.targetGraphic.canvasRenderer.GetColor();
                Assert.That(tint.r,Is.EqualTo(pressed.colors.pressedColor.r).Within(.02f));
                Assert.That(tint.g,Is.EqualTo(pressed.colors.pressedColor.g).Within(.02f));
                Assert.That(tint.b,Is.EqualTo(pressed.colors.pressedColor.b).Within(.02f));
                ExecuteEvents.Execute(pressed.gameObject,pointer,ExecuteEvents.pointerUpHandler);
                var balance=ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value;
                foreach(var button in buttons){Click(button.transform);yield return null;var purchase=UnityEngine.Object.FindObjectOfType<ShopPurchasePopupView>();Assert.That(purchase,Is.Not.Null);Assert.That(purchase.IsOpen,Is.True);Click(purchase.transform.Find("PopupContent/Continue"));yield return new WaitForSecondsRealtime(.18f);yield return null;}
                Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Coins.Value,Is.EqualTo(balance));
                var firstId=buttons[0].GetInstanceID();Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);
                Click(Control("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.3f);Assert.That(cards.GetComponentsInChildren<Button>()[0].GetInstanceID(),Is.EqualTo(firstId));
                var notice=Root.Find("Content/Layers/Toasts/Notice");notice.gameObject.SetActive(false);
                Assert.That(Control("SettingsButton").gameObject.activeInHierarchy,Is.False);
                Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);
                Click(Control("SettingsButton"));yield return null;Click(buttons[0].transform);Assert.That(notice.gameObject.activeSelf,Is.False,"Settings must block underlying offers.");
                buttons[0].onClick.Invoke();Assert.That(notice.gameObject.activeSelf,Is.False,"Stale callbacks must obey settings gate.");
                UnityEngine.Object.FindObjectOfType<SettingsPopupView>().Close();yield return new WaitForSecondsRealtime(.18f);
                Click(Control("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.3f);
                var model=ClutterHuntApp.Interface.GetModel<MenuModel>();model.Loading.Value=true;buttons[0].onClick.Invoke();Assert.That(notice.gameObject.activeSelf,Is.False,"Loading gate must block callbacks.");model.Loading.Value=false;
                Click(buttons[0].transform);Assert.That(UnityEngine.Object.FindObjectOfType<ShopPurchasePopupView>().IsOpen,Is.True,"Released gates allow presses again.");
            }
            finally {gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
