#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class ShopIapPlayModeTests
{
    private sealed class Store:IShopPurchaseStore
    {
        public event Action<ShopStoreTransaction> Pending;public event Action<string,bool> Failed;public event Action ProductsUpdated;
        public string Sku,LocalizedPrice;public int Purchases,Confirms;
        public void Purchase(string sku){Sku=sku;Purchases++;}public void Confirm(string id){Confirms++;}
        public string Price(string sku)=>LocalizedPrice;
        public void Deliver(string id)=>Pending?.Invoke(new ShopStoreTransaction{Sku=Sku,TransactionId=id,IsCurrentPurchase=true});
        public void Fail(bool cancel)=>Failed?.Invoke("Test failure",cancel);
        public void UpdatePrice(){LocalizedPrice="¥8.00";ProductsUpdated?.Invoke();}
    }
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private object previous;private Action<ClutterHuntApp> patch;private Store store;
    private static MainMenuView View=>UnityEngine.Object.FindObjectOfType<MainMenuView>();
    private static MenuModel Menu=>ClutterHuntApp.Interface.GetModel<MenuModel>();
    private static WalletModel Wallet=>ClutterHuntApp.Interface.GetModel<WalletModel>();
    private static ShopPurchasePopupView Popup=>View==null?null:View.GetComponentInChildren<ShopPurchasePopupView>(true);
    private static Button[] Buttons=>(Button[])typeof(MainMenuView).GetField("coinOfferButtons",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(View);
    [SetUp]public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);store=new Store();ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IShopPurchaseStore>(store);};}
    [UnityTearDown]public IEnumerator Cleanup(){yield return SceneManager.LoadSceneAsync("MainMenu");App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static IEnumerator OpenShop(){yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;ClutterHuntApp.Interface.SendCommand(new SelectMenuTabCommand(MenuTab.Shop));yield return new WaitForSecondsRealtime(.3f);}
    [UnityTest]public IEnumerator SixRealButtonsIssueExactSkusAndPendingSuccessNeverOpenFailurePopup()
    {
        yield return OpenShop();var before=Wallet.Coins.Value;
        for(var i=0;i<6;i++)
        {
            Buttons[i].onClick.Invoke();Assert.That(store.Sku,Is.EqualTo(ShopProductCatalog.Skus[i]));
            Assert.That(Popup,Is.Null);Assert.That(Menu.ShopPurchaseOpen.Value,Is.False);Assert.That(Wallet.Coins.Value,Is.EqualTo(before));
            Assert.That(Buttons[i].interactable,Is.False);Buttons[i].onClick.Invoke();Assert.That(store.Purchases,Is.EqualTo(i+1));
            store.Deliver("button-"+i);before+=ShopProductCatalog.Quantities[i];
            Assert.That(Wallet.Coins.Value,Is.EqualTo(before));Assert.That(Menu.ShopPurchaseOpen.Value,Is.False);Assert.That(Popup,Is.Null);
            Assert.That(Buttons[i].interactable,Is.True);
        }
        store.UpdatePrice();Assert.That(Buttons[0].transform.Find("Price").GetComponent<Text>().text,Is.EqualTo("¥8.00"));
    }
    [UnityTest]public IEnumerator FailureAloneOpensOldPopupAndCancelAfterDismissStaysSilent()
    {
        yield return OpenShop();var before=Wallet.Coins.Value;
        Buttons[0].onClick.Invoke();Assert.That(Popup,Is.Null);store.Fail(false);yield return null;
        Assert.That(Menu.ShopPurchaseOpen.Value,Is.True);Assert.That(Popup.IsOpen,Is.True);
        Assert.That(Popup.transform.Find("PopupContent/Inset/Message").GetComponent<Text>().text,Is.EqualTo("Purchase failed!"));
        Popup.transform.Find("PopupContent/Continue").GetComponent<Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Menu.ShopPurchaseOpen.Value,Is.False);Assert.That(Popup.IsOpen,Is.False);
        Buttons[1].onClick.Invoke();store.Fail(true);yield return null;Assert.That(Popup.IsOpen,Is.False);Assert.That(Menu.ShopPurchaseOpen.Value,Is.False);
        Assert.That(Wallet.Coins.Value,Is.EqualTo(before));Assert.That(store.Confirms,Is.Zero);
    }
    [UnityTest]public IEnumerator PaidCallbackAfterMenuDestructionStillSettlesWithoutOrphanPopup()
    {
        yield return OpenShop();var before=Wallet.Coins.Value;Buttons[0].onClick.Invoke();
        var active=SceneManager.GetActiveScene();var empty=SceneManager.CreateScene("Purchase callback owner test");SceneManager.SetActiveScene(empty);
        yield return SceneManager.UnloadSceneAsync(active);Assert.That(View,Is.Null);
        store.Deliver("after-destruction");Assert.That(Wallet.Coins.Value,Is.EqualTo(before+1000));Assert.That(store.Confirms,Is.EqualTo(1));
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;Assert.That(Popup,Is.Null);Assert.That(Menu.ShopPurchaseOpen.Value,Is.False);
    }
}
#endif
