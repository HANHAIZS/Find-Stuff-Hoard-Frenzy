using System;
using System.Collections.Generic;

namespace ClutterHunt
{
    // Presentation vocabulary; category IDs and encrypted definitions keep their original values.
    public static class LevelCategoryNames
    {
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "杂志", "Magazines" },
            { "照片", "Photos" },
            { "零食", "Snacks" },
            { "电子产品", "Electronics" },
            { "衣物", "Clothes" },
            { "帽子", "Hats" },
            { "交通玩具", "Toy Vehicles" },
            { "衣架", "Hangers" },
            { "毛绒玩偶", "Stuffed Toys" },
            { "上衣", "Tops" },
            { "袜子", "Socks" },
            { "手机", "Phones" },
            { "钥匙", "Keys" },
            { "眼镜", "Glasses" },
            { "毛巾", "Towels" },
            { "手提包", "Handbags" },
            { "短裤", "Shorts" },
            { "书籍", "Books" },
            { "裙装与短裤", "Skirts & Shorts" },
            { "长裤", "Pants" },
            { "纸箱", "Boxes" },
            { "书包", "Backpacks" },
            { "啤酒瓶", "Beer Bottles" },
            { "废纸", "Crumpled Paper" },
            { "乐器", "Instruments" },
            { "果皮", "Fruit Peels" },
            { "零食袋", "Snack Bags" },
            { "易拉罐", "Drink Cans" },
            { "化妆品", "Makeup" },
            { "鞋子", "Shoes" },
            { "短裙", "Skirts" },
            { "手套", "Gloves" },
            { "书刊", "Books" },
            { "花盆", "Plant Pots" },
            { "体育用品", "Sports Gear" },
            { "梳子", "Combs" },
            { "围裙", "Aprons" },
            { "杯具", "Drinkware" },
            { "纸袋", "Paper Bags" },
            { "帆布袋", "Tote Bags" },
            { "蛋糕盒", "Cake Boxes" },
            { "甜甜圈", "Donuts" },
            { "餐具", "Tableware" },
            { "三明治", "Sandwiches" },
            { "包装袋", "Shopping Bags" },
            { "牛奶", "Milk" },
            { "面包", "Bread" },
            { "夹子", "Tongs" },
            { "咖啡杯", "Coffee Cups" },
            { "纸巾", "Tissues" },
            { "水壶", "Water Bottles" },
            { "揉皱物", "Crumpled Paper" },
            { "扫把", "Brooms" },
            { "抱枕", "Cushions" },
            { "插座", "Power Strips" },
            { "花瓶", "Vases" },
            { "烟灰缸", "Ashtrays" },
            { "纸杯", "Paper Cups" },
            { "补剂瓶", "Supplements" },
            { "握力器", "Hand Grips" },
            { "背包", "Backpacks" },
            { "维修工具", "Tools" },
            { "跳绳", "Jump Ropes" },
            { "短柄清洁器", "Dustpans" },
            { "长柄拖把", "Mops" },
            { "彩球", "Balls" },
            { "宠物笼子", "Pet Cages" },
            { "逗猫棒", "Cat Wands" },
            { "口罩", "Face Masks" },
            { "罐头", "Canned Food" },
            { "药瓶", "Medicine" },
            { "水盆", "Basins" },
            { "猫粮", "Cat Food" },
            { "拖把", "Mops" },
            { "猫砂", "Cat Litter" },
            { "刷子", "Brushes" },
        };

        public static string English(string source)
        {
            if (string.IsNullOrWhiteSpace(source)) return "Items";
            if (Names.TryGetValue(source, out var english)) return english;
            foreach (var character in source)
                if (character >= '\u3400' && character <= '\u9fff') return "Items";
            return source;
        }
    }
}
