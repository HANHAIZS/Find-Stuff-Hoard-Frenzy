using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class ResponsiveLayoutTests
    {
        private static readonly Vector2 DesignSize = new Vector2(720, 1560);

        [Test]
        public void NotchedDeviceSafeAreaIsNormalizedAgainstTheRenderedCanvas()
        {
            var viewport = new Rect(0, 0, 1284, 2778);
            var safe = new Rect(0, 102, 1284, 2535);
            var anchors = Invoke<Rect>("SafeAreaAnchors", viewport, safe);

            Assert.That(anchors.xMin, Is.Zero);
            Assert.That(anchors.xMax, Is.EqualTo(1));
            Assert.That(anchors.yMin * viewport.height, Is.EqualTo(102).Within(0.01f));
            Assert.That(anchors.yMax * viewport.height, Is.EqualTo(2637).Within(0.01f));
        }

        [TestCase(1284f, 2778f, 1440f, true)]
        [TestCase(750f, 1334f, 1440f, true)]
        [TestCase(1080f, 2520f, 1440f, true)]
        [TestCase(1080f, 2520f, 1033f, false)]
        public void RoomCoversTheScreenAndPanStopsAtTheArtwork(float width, float height,
            float artWidth, bool scrolls)
        {
            var viewport = new Rect(-width / 2, -height / 2, width, height);
            var art = new Vector2(artWidth, 1560f);
            var scale = Invoke<Vector2>("RoomScale", viewport.size, art, DesignSize, scrolls);
            var boardSize = Vector2.Scale(DesignSize, scale);
            var limit = scrolls ? Invoke<float>("HorizontalLimit", art.x, width / scale.x) : 0f;
            foreach (var offset in new[] { -limit, limit })
            {
                var center = Vector2.right * (offset * scale.x);
                var board = new Rect(center - boardSize * 0.5f, boardSize);
                var uv = Invoke<Rect>("BackgroundUv", viewport, board, art, DesignSize);
                Assert.That(uv.xMin, Is.GreaterThanOrEqualTo(-0.0001f));
                Assert.That(uv.xMax, Is.LessThanOrEqualTo(1.0001f));
                Assert.That(uv.yMin, Is.EqualTo(0).Within(0.0001f));
                Assert.That(uv.yMax, Is.EqualTo(1).Within(0.0001f));
                if (!scrolls)
                    Assert.That(board.width, Is.LessThanOrEqualTo(width + 0.001f));
            }
        }

        private static T Invoke<T>(string name, params object[] args)
        {
            var layout = typeof(FirstLevelView).Assembly.GetType("ClutterHunt.PortraitScale");
            var method = layout.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "Missing layout calculation " + name);
            return (T)method.Invoke(null, args);
        }
    }
}
