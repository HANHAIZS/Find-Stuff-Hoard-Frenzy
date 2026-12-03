using System;
using System.Linq;
using NUnit.Framework;
using ClutterHunt;
public sealed class ShopIapCatalogTests
{
    [Test] public void SixButtonsHaveTheExactStoreProductIds()
    {
        var type=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.ShopProductCatalog");
        Assert.That(type,Is.Not.Null,"Shop requires a real SKU catalog.");
        var all=(string[])type.GetField("Skus").GetValue(null);
        Assert.That(all,Is.EqualTo(new[]{1000,5000,10000,25000,50000,100000}.Select(n=>"com.room.diy.design.coins."+n).ToArray()));
    }
}
