using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class LevelCategoryNamesTests
    {
        private static string English(string source)
        {
            var type = typeof(FirstLevelView).Assembly.GetType("ClutterHunt.LevelCategoryNames");
            Assert.That(type, Is.Not.Null, "Category names need a presentation localization catalog.");
            return (string)type.GetMethod("English", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { source });
        }
        [TestCase("交通玩具", "Toy Vehicles")]
        [TestCase("短柄清洁器", "Dustpans")]
        [TestCase("水壶", "Water Bottles")]
        [TestCase("餐具", "Tableware")]
        [TestCase("包装袋", "Shopping Bags")]
        [TestCase("裙装与短裤", "Skirts & Shorts")]
        [TestCase("揉皱物", "Crumpled Paper")]
        [TestCase("长柄拖把", "Mops")]
        [TestCase("Target", "Target")]
        [TestCase("未分类新物品", "Items")]
        [TestCase(null, "Items")]
        public void UsesEverydayObjectNamesAndSafeFallback(string source, string expected)
        {
            Assert.That(English(source), Is.EqualTo(expected));
        }
        [Test] public void EveryAuthoredCategoryInAllSevenLevelsIsTranslatedWithoutFallback()
        {
            for (var level = 1; level <= 7; level++)
            {
                var data = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level" + level.ToString("00") + ".bytes");
                foreach (var order in EncryptedLevelReader.Read(data.bytes).orders)
                {
                    var name = English(order.label);
                    Assert.That(name, Is.Not.EqualTo("Items"), "Missing authored category: " + order.label);
                    Assert.That(name.Any(c => c >= 0x3400 && c <= 0x9fff), Is.False, order.label);
                    Assert.That(name.Length, Is.LessThanOrEqualTo(18), "Keep category headers concise.");
                }
            }
        }
    }
}
