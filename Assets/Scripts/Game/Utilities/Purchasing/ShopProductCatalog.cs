using System;
namespace ClutterHunt
{
    public static class ShopProductCatalog
    {
        public static readonly int[] Quantities={1000,5000,10000,25000,50000,100000};
        public static readonly string[] Skus={"com.room.diy.design.coins.1000","com.room.diy.design.coins.5000","com.room.diy.design.coins.10000","com.room.diy.design.coins.25000","com.room.diy.design.coins.50000","com.room.diy.design.coins.100000"};
        public static int Coins(string sku){var i=Array.IndexOf(Skus,sku);return i<0?0:Quantities[i];}
    }
}
