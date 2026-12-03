using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
using UnityEngine.Purchasing;
public sealed class ShopNativeAdapterTests
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static void Call(object target,string method,params object[] arguments)
    {var info=target.GetType().GetMethod(method,Private);Assert.That(info,Is.Not.Null,method);info.Invoke(target,arguments);}
    [Test]public void IdleDisconnectDoesNotInventAPurchaseFailure()
    {
        var store=new UnityShopPurchaseStore();var failures=0;store.Failed+=(m,c)=>failures++;
        Call(store,"HandleDisconnect");Assert.That(failures,Is.Zero);
    }
    [Test]public void FailedRestoreInvalidatesReadinessAndOnlyActiveRequestShowsFailure()
    {
        var store=new UnityShopPurchaseStore();var type=store.GetType();var failures=0;store.Failed+=(m,c)=>failures++;
        type.GetField("ready",Private).SetValue(store,true);type.GetField("requested",Private).SetValue(store,ShopProductCatalog.Skus[0]);
        Call(store,"HandleRestoreFailure");Assert.That((bool)type.GetField("ready",Private).GetValue(store),Is.False);Assert.That(failures,Is.EqualTo(1));
        Call(store,"HandleRestoreFailure");Assert.That(failures,Is.EqualTo(1));
    }
    // Exercise the adapter's actual typed SDK callback, including its original inline handler.
    // A partial fetch for an unrelated SKU must never clear the selected purchase request.
    private static void ProductFetchFailed(UnityShopPurchaseStore store,params string[] missing)
    {
        var failure=(ProductFetchFailed)Activator.CreateInstance(typeof(ProductFetchFailed),Private|BindingFlags.Public,null,
            new object[]{missing.Select(sku=>new ProductDefinition(sku,ProductType.Consumable)).ToList(),"Partial catalog response"},null);
        var handler=typeof(UnityShopPurchaseStore).GetMethods(Private).Single(m=>
            m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType==typeof(ProductFetchFailed));
        handler.Invoke(store,new object[]{failure});
    }
    [Test]public void ColdPurchaseSurvivesUnavailableOtherSkusAndLatePartialFailure()
    {
        var store=new UnityShopPurchaseStore();var type=store.GetType();var failures=0;store.Failed+=(m,c)=>failures++;
        type.GetField("requested",Private).SetValue(store,"com.room.diy.design.coins.1000");
        ProductFetchFailed(store,"com.room.diy.design.coins.5000","com.room.diy.design.coins.100000");
        Assert.That(failures,Is.Zero,"A missing unselected SKU must not produce a first-purchase failure popup.");
        Assert.That(type.GetField("requested",Private).GetValue(store),Is.EqualTo("com.room.diy.design.coins.1000"));
        // Purchase restoration may finish after the product callbacks; readiness must survive late partial failure too.
        type.GetField("ready",Private).SetValue(store,true);type.GetField("issued",Private).SetValue(store,true);
        ProductFetchFailed(store,"com.room.diy.design.coins.5000");
        Assert.That(failures,Is.Zero);Assert.That(type.GetField("ready",Private).GetValue(store),Is.True);
        Assert.That(type.GetField("issued",Private).GetValue(store),Is.True);
    }
    [TestCase(false)] [TestCase(true)]
    public void MissingSelectedSkuOrUnspecifiedCatalogFailureStillFailsOnce(bool unspecified)
    {
        var store=new UnityShopPurchaseStore();var type=store.GetType();var failures=0;store.Failed+=(m,c)=>failures++;
        type.GetField("requested",Private).SetValue(store,"com.room.diy.design.coins.1000");
        var missing=unspecified?new string[0]:new[]{"com.room.diy.design.coins.1000","com.room.diy.design.coins.5000"};
        ProductFetchFailed(store,missing);ProductFetchFailed(store,missing);
        Assert.That(failures,Is.EqualTo(1));Assert.That(type.GetField("requested",Private).GetValue(store),Is.Null);
        Assert.That(type.GetField("ready",Private).GetValue(store),Is.False);
    }
    [TestCase(PurchaseFailureReason.Unknown,false)]
    [TestCase(PurchaseFailureReason.DuplicateTransaction,true)]
    public void ConfirmationCallbackOwnsRetirementAndAsynchronousFailureKeepsOrderForRetry(PurchaseFailureReason reason,bool alreadyFinished)
    {
        var store=new UnityShopPurchaseStore();var type=store.GetType();var confirms=0;var failures=0;store.Failed+=(m,c)=>failures++;
        var send=type.GetField("confirmOrder",Private);Assert.That(send,Is.Not.Null,"Native confirm must be independently testable.");
        send.SetValue(store,new Action<PendingOrder>(_=>confirms++));
        var cart=new Cart((Product)typeof(Product).GetMethod("CreateUnknownProduct",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(string)},null).Invoke(null,new object[]{ShopProductCatalog.Skus[0]}));var info=(IOrderInfo)Activator.CreateInstance(typeof(PendingOrder).Assembly.GetType("UnityEngine.Purchasing.OrderInfo"),BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,new object[]{"receipt","ack","Test"},null);var order=new PendingOrder(cart,info);
        store.Pending+=transaction=>store.Confirm(transaction.TransactionId);
        Call(store,"Receive",order,false);
        var pending=(IDictionary)type.GetField("pending",Private).GetValue(store);Assert.That(confirms,Is.EqualTo(1));Assert.That(pending.Count,Is.EqualTo(1));
        Call(store,"HandleConfirmed",new FailedOrder(order,reason,"retry"));
        Assert.That(pending.Count,Is.EqualTo(alreadyFinished?0:1));Assert.That(failures,Is.Zero);
        Call(store,"HandleConfirmed",new ConfirmedOrder(cart,info));Assert.That(pending.Count,Is.Zero);
    }
}
