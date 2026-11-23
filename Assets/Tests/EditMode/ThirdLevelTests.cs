using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class ThirdLevelTests
    {
        [Test]
        public void EncryptedRoomMatchesOrdersAndIncludesBothSides()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level03.bytes");
            Assert.That(asset, Is.Not.Null, "Third level data needs to be installed.");
            var level = EncryptedLevelReader.Read(asset.bytes);
            Assert.That(level.title, Is.EqualTo("我的房间"));
            Assert.That(level.placements, Has.Length.EqualTo(200));
            Assert.That(level.shapes, Has.Length.EqualTo(126));
            Assert.That(level.orders, Has.Length.EqualTo(38));
            Assert.That(level.orders.Take(2).Select(order => (order.category, order.target)),
                Is.EqualTo(new[] { (47, 5), (50, 5) }));
            Assert.That(level.orders.Sum(order => order.target), Is.EqualTo(200));
            Assert.That(level.placements.Min(item => item.position.x), Is.LessThan(-600f));
            Assert.That(level.placements.Max(item => item.position.x), Is.GreaterThan(600f));
            Assert.That(level.shapes.All(shape => shape.rings.Length > 0), Is.True);
            var modified = (byte[])asset.bytes.Clone();
            modified[36] ^= 1;
            Assert.Throws<InvalidDataException>(() => EncryptedLevelReader.Read(modified));
        }

        [TestCase(720f, 360f)]
        [TestCase(900f, 270f)]
        [TestCase(1500f, 0f)]
        public void HorizontalTravelStopsWhereTheArtworkEnds(float visibleWidth, float expected)
        {
            var method = typeof(FirstLevelView).Assembly.GetType("ClutterHunt.PortraitScale")
                .GetMethod("HorizontalLimit", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "The viewport must constrain horizontal travel.");
            Assert.That((float)method.Invoke(null, new object[] { 1440f, visibleWidth }), Is.EqualTo(expected));
        }
    }
}
