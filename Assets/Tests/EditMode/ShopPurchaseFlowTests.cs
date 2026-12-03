using System;
using System.Collections.Generic;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
public sealed class ShopPurchaseFlowTests
{
    public sealed class FakeStore:IShopPurchaseStore
    {
        public event Action<ShopStoreTransaction> Pending;
        public event Action<string,bool> Failed;
        public event Action ProductsUpdated;
        public string LastSku;public int Purchases,Confirmed;
        public void Purchase(string sku){LastSku=sku;Purchases++;}
        public void Confirm(string transaction){Confirmed++;}
        public string Price(string sku)=>null;
        public void Deliver(string sku,string id,bool current=true)=>Pending?.Invoke(new ShopStoreTransaction{Sku=sku,TransactionId=id,IsCurrentPurchase=current});
        public void Fail(bool cancel)=>Failed?.Invoke("Test failure",cancel);
    }
    private sealed class Store:ISaveStore
    {
        private readonly MemorySaveStore inner=new MemorySaveStore();public bool FailWrite;
        public bool TryRead(string s,out string v)=>inner.TryRead(s,out v);
        public bool TryReadBackup(string s,out string v)=>inner.TryReadBackup(s,out v);
        public void Write(string s,string v){if(FailWrite&&s=="clutter-hunt-wallet")throw new Exception("disk");inner.Write(s,v);}
        public void Restore(string s,string v)=>inner.Restore(s,v);public void Delete(string s)=>inner.Delete(s);
    }
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private object previous;private Action<ClutterHuntApp> patch;private Store save;private FakeStore fake;private IArchitecture app;
    private WalletModel Wallet=>app.GetModel<WalletModel>();private ShopPurchaseModel Model=>app.GetModel<ShopPurchaseModel>();
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;save=new Store();Fresh();}
    private void Fresh(){AppField.SetValue(null,null);fake=new FakeStore();ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(save);a.RegisterUtility<IShopPurchaseStore>(fake);};app=ClutterHuntApp.Interface;app.SendCommand(new SelectMenuTabCommand(MenuTab.Shop));}
    [TearDown]public void Cleanup(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
    public void ExactSkuStaysPendingThenGrantsOnlyCatalogAmountAndAcknowledgesOnce(int index)
    {
        var before=Wallet.Coins.Value;var sku=ShopProductCatalog.Skus[index];Assert.That(app.SendCommand<bool>(new BuyShopCoinsCommand(sku)),Is.True);
        Assert.That(fake.LastSku,Is.EqualTo(sku));Assert.That(Model.Busy.Value,Is.True);Assert.That(Model.Failure.Value,Is.Null);
        Assert.That(app.GetModel<MenuModel>().ShopPurchaseOpen.Value,Is.False);Assert.That(Wallet.Coins.Value,Is.EqualTo(before));
        Assert.That(app.SendCommand<bool>(new BuyShopCoinsCommand(sku)),Is.False);Assert.That(fake.Purchases,Is.EqualTo(1));
        fake.Deliver(sku,"transaction");Assert.That(Wallet.Coins.Value,Is.EqualTo(before+ShopProductCatalog.Quantities[index]));
        Assert.That(Model.Busy.Value,Is.False);Assert.That(Model.Failure.Value,Is.Null);Assert.That(fake.Confirmed,Is.EqualTo(1));
        save.TryRead("clutter-hunt-wallet",out var raw);Assert.That(raw,Does.Contain("transaction"));
    }
    [Test] public void FailureShowsMessageButCancellationDoesNotAndNeitherGrants()
    {
        var before=Wallet.Coins.Value;app.SendCommand<bool>(new BuyShopCoinsCommand(ShopProductCatalog.Skus[0]));fake.Fail(false);
        Assert.That(Model.Failure.Value,Is.Not.Empty);Assert.That(Model.Busy.Value,Is.False);Assert.That(Wallet.Coins.Value,Is.EqualTo(before));
        app.SendCommand<bool>(new BuyShopCoinsCommand(ShopProductCatalog.Skus[0]));fake.Fail(true);
        Assert.That(Model.Failure.Value,Is.Null);Assert.That(Wallet.Coins.Value,Is.EqualTo(before));Assert.That(fake.Confirmed,Is.Zero);
    }
    [Test] public void DuplicateCallbackAfterWalletWritesAndRestartCannotDoubleGrant()
    {
        var sku=ShopProductCatalog.Skus[0];app.SendCommand<bool>(new BuyShopCoinsCommand(sku));fake.Deliver(sku,"durable");var granted=Wallet.Coins.Value;
        fake.Deliver(sku,"durable",false);Assert.That(Wallet.Coins.Value,Is.EqualTo(granted));
        app.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Coins));var afterNormalSave=Wallet.Coins.Value;
        Fresh();Assert.That(Wallet.Coins.Value,Is.EqualTo(afterNormalSave));fake.Deliver(sku,"durable",false);
        Assert.That(Wallet.Coins.Value,Is.EqualTo(afterNormalSave));Assert.That(fake.Confirmed,Is.EqualTo(1));
    }
    [Test] public void FailedSaveNeverGrantsOrConfirmsAndRedeliveryCanRecover()
    {
        var sku=ShopProductCatalog.Skus[0];var before=Wallet.Coins.Value;app.SendCommand<bool>(new BuyShopCoinsCommand(sku));save.FailWrite=true;
        fake.Deliver(sku,"retry");Assert.That(Wallet.Coins.Value,Is.EqualTo(before));Assert.That(fake.Confirmed,Is.Zero);Assert.That(Model.Failure.Value,Is.Not.Empty);
        save.FailWrite=false;fake.Deliver(sku,"retry",false);Assert.That(Wallet.Coins.Value,Is.EqualTo(before+1000));Assert.That(fake.Confirmed,Is.EqualTo(1));Assert.That(Model.Failure.Value,Is.Null);
    }
    [Test] public void KnownUnwritableWalletPreventsOpeningNativePayment()
    {
        var serializer=new JsonUtilitySaveSerializer();var payload=serializer.Serialize(new WalletSaveData());
        save.Write("clutter-hunt-wallet",serializer.Serialize(new SaveEnvelope{Version=99,Payload=payload,Checksum=SaveChecksum.Compute(99,payload)}));
        Fresh();Assert.That(app.SendCommand<bool>(new BuyShopCoinsCommand(ShopProductCatalog.Skus[0])),Is.False);
        Assert.That(fake.Purchases,Is.Zero);Assert.That(Model.Failure.Value,Is.Not.Empty);
    }
    [Test] public void WalletCapacityOverflowPreventsOpeningNativePayment()
    {
        Wallet.Coins.Value=int.MaxValue;
        Assert.That(app.SendCommand<bool>(new BuyShopCoinsCommand(ShopProductCatalog.Skus[0])),Is.False);Assert.That(fake.Purchases,Is.Zero);
    }
    [Test] public void UnknownProductOrMissingTransactionNeverGrantsOrConfirms()
    {
        var before=Wallet.Coins.Value;Assert.That(app.SendCommand<bool>(new BuyShopCoinsCommand("unknown")),Is.False);
        fake.Deliver("unknown","id");fake.Deliver(ShopProductCatalog.Skus[0],null);
        Assert.That(Wallet.Coins.Value,Is.EqualTo(before));Assert.That(fake.Confirmed,Is.Zero);
    }
}
