using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class FourthLevelTests
    {
        [Test]
        public void EncryptedLevelReadsAll203PlacementsAndSupportsIndependentIndices()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level04.bytes");
            Assert.That(asset, Is.Not.Null);
            var level = EncryptedLevelReader.Read(asset.bytes);
            Assert.That(level.placements.Length, Is.EqualTo(203));
            Assert.That(level.shapes.Length, Is.EqualTo(112));
            Assert.That(level.orders.Length, Is.EqualTo(40));
            Assert.That(level.orders.Sum(order => order.target), Is.EqualTo(203));
            Assert.That(level.orders.Take(2).Select(order => order.category), Is.EqualTo(new[] { 47, 43 }));

            var app = ClutterHuntApp.Interface;
            app.SendCommand(new StartLevelCommand(level));
            var model = app.GetModel<LevelModel>();
            for (var index = 0; index < 203; index++)
                Assert.That(model.HasItem(index), Is.True, $"Missing initial item {index}");
        }

        [Test]
        public void OpenContourAndHighIndicesRemainIndependent()
        {
            var solid = Rectangle(2);
            var shell = new[] { new LevelRing { points = Rectangle(18) }, new LevelRing { points = Rectangle(9) } };
            var placements = Enumerable.Range(0, 203).Select(i => new LevelPlacement
            {
                shape = 0, scale = Vector2.one, position = new Vector2(i * 64, 0)
            }).ToArray();
            placements[192].position = Vector2.zero;
            placements[192].shape = 1;
            var level = new LevelDefinition
            {
                title = "Outline fixture",
                shapes = new[]
                {
                    new LevelShape { category = 10, outline = solid },
                    new LevelShape { category = 10, rings = shell }
                },
                placements = placements,
                orders = new[] { new LevelOrder { category = 10, target = 203 } }
            };

            var app = ClutterHuntApp.Interface;
            app.SendCommand(new StartLevelCommand(level));
            var model = app.GetModel<LevelModel>();
            Assert.That(app.SendCommand(new PickLevelItemCommand(Vector2.zero)).Item, Is.EqualTo(0));
            Assert.That(model.HasItem(64) && model.HasItem(128) && model.HasItem(192), Is.True);
            Assert.That(app.SendCommand(new PickLevelItemCommand(new Vector2(14, 0))).Item, Is.EqualTo(192));
            Assert.That(app.SendCommand(new PickLevelItemCommand(placements[128].position)).Item, Is.EqualTo(128));
            Assert.That(model.HasItem(64), Is.True);
            Assert.That(model.RemainingCount, Is.EqualTo(200));
        }

        private static Vector2[] Rectangle(float size) => new[]
        {
            new Vector2(-size, -size), new Vector2(size, -size),
            new Vector2(size, size), new Vector2(-size, size)
        };
    }
}
