using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class FirstLevelTests
    {
        [Test]
        public void AuthenticLevelContainsExpectedBoardAndRejectsTamperedCiphertext()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level01.bytes");
            Assert.That(asset, Is.Not.Null);
            var level = EncryptedLevelReader.Read(asset.bytes);
            Assert.That(level.title, Is.EqualTo("Courtyard Cleanup"));
            Assert.That(level.placements, Has.Length.EqualTo(24));
            Assert.That(level.shapes, Has.Length.EqualTo(24));
            Assert.That(level.orders.Select(order => order.target), Is.EqualTo(new[] { 4, 4, 4, 4, 4, 4 }));
            var altered = (byte[])asset.bytes.Clone();
            altered[32] ^= 1;
            Assert.Throws<InvalidDataException>(() => EncryptedLevelReader.Read(altered));
        }

        [TestCase(720f, 1560f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        public void BackgroundMapsBoardToTheSameArtworkOnDifferentScreens(float width, float height)
        {
            var viewport = new Rect(0f, 0f, width, height);
            const float artWidth = 1033f;
            const float artHeight = 1560f;
            var scale = Mathf.Min(width / 720f, height / 1560f);
            var boardSize = new Vector2(720f, 1560f) * scale;
            var board = new Rect(viewport.center - boardSize / 2f, boardSize);

            var layout = typeof(FirstLevelView).Assembly.GetType("ClutterHunt.PortraitScale");
            Assert.That(layout, Is.Not.Null);
            var method = layout.GetMethod("BackgroundUv",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "The room needs a viewport-to-art mapping.");
            var uv = (Rect)method.Invoke(null, new object[]
            {
                viewport, board, new Vector2(artWidth, artHeight), new Vector2(720f, 1560f)
            });

            var boardCenterUv = uv.min + Vector2.Scale(
                Rect.PointToNormalized(viewport, board.center), uv.size);
            Assert.That(boardCenterUv.x, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(boardCenterUv.y, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(uv.width * board.width / viewport.width * artWidth, Is.EqualTo(720f).Within(0.001f));
            Assert.That(uv.height * board.height / viewport.height * artHeight, Is.EqualTo(1560f).Within(0.001f));
        }

        [Test]
        public void TopPolygonIsSelectedAndCoveredItemRemainsOnTheBoard()
        {
            var level = MakeLevel(1);
            level.placements[1].position = new Vector2(8, 0);
            var model = Start(level);
            var blocked = Pick(-8);
            Assert.That(blocked.Status, Is.EqualTo(PickupStatus.Covered));
            Assert.That(model.HasItem(0), Is.True);
            Assert.That(Pick(2).Item, Is.EqualTo(1));
            Assert.That(Pick(-8).Item, Is.EqualTo(0));
        }

        private static int Hint(params Vector2[] points)
        {
            var system=ClutterHuntApp.Interface.GetSystem<LevelSystem>();var method=typeof(LevelSystem).GetMethod("FindCollectableHint");
            Assert.That(method,Is.Not.Null,"Missing read-only collectable-hint query.");
            var result=method.Invoke(system,new object[]{points});return (int)result.GetType().GetField("Item").GetValue(result);
        }
        [Test] public void IdleHintChoosesOnlyActiveOrderItemsAndDoesNotCollectThem()
        {
            var model=Start(MakeLevel(1));var count=model.RemainingCount;
            Assert.That(Hint(new Vector2(120,0),Vector2.zero),Is.EqualTo(0));Assert.That(Hint(new Vector2(120,0)),Is.EqualTo(-1));
            Assert.That(model.RemainingCount,Is.EqualTo(count));Assert.That(model.Stash,Is.Empty);Assert.That(model.CollectedAt(0),Is.Zero);
        }
        [Test] public void IdleHintRejectsCoveredItemsThenFindsThemAfterTheBlockerIsRemoved()
        {
            var level=MakeLevel(1);level.placements[1].position=new Vector2(8,0);var model=Start(level);
            Assert.That(Hint(new Vector2(-8,0)),Is.EqualTo(-1));Assert.That(Hint(new Vector2(-8,0),new Vector2(8,0)),Is.EqualTo(1));
            Pick(8);Assert.That(Hint(new Vector2(-8,0)),Is.EqualTo(0));
            typeof(LevelModel).GetProperty("Status").SetValue(model,LevelStatus.Failed);Assert.That(Hint(new Vector2(-8,0)),Is.EqualTo(-1));
        }

        [Test]
        public void NewOrderCollectsMatchingStashAndCanCompleteTheLevel()
        {
            var model = Start(MakeLevel(1));
            Assert.That(Pick(120).Status, Is.EqualTo(PickupStatus.Stash));
            Assert.That(model.Stash.Count, Is.EqualTo(1));
            Assert.That(Pick(0).Status, Is.EqualTo(PickupStatus.Order));
            Assert.That(model.Stash, Is.Empty);
            Assert.That(Pick(60).Status, Is.EqualTo(PickupStatus.Order));
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Won));
            Assert.That(model.RemainingCount, Is.Zero);
        }

        [Test]
        public void FullStashEndsTheRoundAndRestartRestoresState()
        {
            var level = MakeLevel(LevelModel.StashCapacity);
            var model = Start(level);
            for (var index = 2; index < level.placements.Length; index++)
                Assert.That(Pick(index * 60).Status, Is.EqualTo(PickupStatus.Stash));
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
            Assert.That(Pick(0).Status, Is.EqualTo(PickupStatus.Ignored));
            Assert.That(model.HasItem(0), Is.True);
            Start(level);
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Playing));
            Assert.That(model.Stash, Is.Empty);
            Assert.That(model.HasItem(level.placements.Length - 1), Is.True);
        }

        [Test]
        public void ExtraOrderBoxTakesMatchingStashAndKeepsTheRoundOpen()
        {
            var level = MakeLevel(2);
            level.tapToUnlockExtras = true;
            var model = Start(level);
            Assert.That(Pick(120).Status, Is.EqualTo(PickupStatus.Stash));

            Assert.That(Unlock(), Is.True);
            Assert.That(Unlock(), Is.False);
            Assert.That(model.OrderAt(2), Is.SameAs(level.orders[2]));
            Assert.That(model.CollectedAt(2), Is.EqualTo(1));
            Assert.That(model.Stash, Is.Empty);

            Pick(0);
            Pick(60);
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Playing));
            var last = Pick(180);
            Assert.That(last.Status, Is.EqualTo(PickupStatus.Order));
            Assert.That(last.Destination, Is.EqualTo(2));
            Assert.That(last.Order, Is.SameAs(level.orders[2]));
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Won));
        }

        [TestCase(false, 5)]
        [TestCase(true, 6)]
        public void RoundEndsAtTheCapacityOfTheOpenedStashSlots(bool tapToUnlock, int capacity)
        {
            var level = MakeLevel(7);
            level.tapToUnlockExtras = tapToUnlock;
            var model = Start(level);
            Assert.That(Unlock(6), Is.EqualTo(tapToUnlock));
            Assert.That(Unlock(6), Is.False);
            Assert.That(Unlock(7), Is.False);
            Assert.That(model.CurrentStashCapacity, Is.EqualTo(capacity));
            for (var index = 0; index < capacity; index++)
            {
                var pickup = Pick((index + 2) * 60);
                Assert.That(pickup.Status, Is.EqualTo(PickupStatus.Stash));
                var slot = index == 5 ? 6 : index;
                Assert.That(pickup.Destination, Is.EqualTo(slot));
                Assert.That(model.StashedItemAt(slot), Is.EqualTo(pickup.Item));
            }
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
            Assert.That(Unlock(5), Is.False);

            Start(level);
            Assert.That(model.OrderSlotCount, Is.EqualTo(2));
            Assert.That(model.CurrentStashCapacity, Is.EqualTo(5));
            Assert.That(model.Stash, Is.Empty);
            Assert.That(model.IsStashSlotOpen(6), Is.False);
        }

        [Test]
        public void BothExtraStashSlotsCanBeUsedAfterOpeningInReverseOrder()
        {
            var level = MakeLevel(7);
            level.tapToUnlockExtras = true;
            var model = Start(level);
            Assert.That(Unlock(6), Is.True);
            for (var index = 0; index < 5; index++)
                Pick((index + 2) * 60);
            Assert.That(Unlock(5), Is.True);
            Assert.That(model.CurrentStashCapacity, Is.EqualTo(7));
            Assert.That(Pick(420).Destination, Is.EqualTo(6));
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Playing));
            Assert.That(Pick(480).Destination, Is.EqualTo(5));
            Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
        }

        private static bool Unlock(int? stashSlot = null) =>
            ClutterHuntApp.Interface.SendCommand(new UnlockLevelStorageCommand(stashSlot));

        private static LevelModel Start(LevelDefinition level)
        {
            var app = ClutterHuntApp.Interface;
            app.SendCommand(new StartLevelCommand(level));
            return app.GetModel<LevelModel>();
        }

        private static Pickup Pick(float x) =>
            ClutterHuntApp.Interface.SendCommand(new PickLevelItemCommand(new Vector2(x, 0)));

        private static LevelDefinition MakeLevel(int extra)
        {
            var outline = new[] { new Vector2(-10, -10), new Vector2(10, -10),
                new Vector2(10, 10), new Vector2(-10, 10) };
            return new LevelDefinition
            {
                title = "Test",
                orders = new[] {
                    new LevelOrder { category = 1, label = "A", target = 1 },
                    new LevelOrder { category = 2, label = "B", target = 1 },
                    new LevelOrder { category = 3, label = "C", target = extra },
                },
                shapes = new[] {
                    new LevelShape { category = 1, outline = outline },
                    new LevelShape { category = 2, outline = outline },
                    new LevelShape { category = 3, outline = outline },
                },
                placements = Enumerable.Range(0, extra + 2).Select(index => new LevelPlacement
                {
                    shape = Math.Min(2, index),
                    position = new Vector2(index * 60, 0),
                    scale = Vector2.one,
                }).ToArray(),
            };
        }
    }
}
