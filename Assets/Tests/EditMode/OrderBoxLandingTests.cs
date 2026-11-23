using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class OrderBoxLandingTests
    {
        [Test]
        public void LandingPoseCompressesThenLiftsAndReturnsToRest()
        {
            var method = typeof(FirstLevelView).GetMethod("OrderBoxLandingPose",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "The order box needs a landing curve.");
            Vector3 Pose(float progress) => (Vector3)method.Invoke(null, new object[] { progress });
            var rest = new Vector3(1, 1, 0);
            Assert.That(Pose(0), Is.EqualTo(rest));
            var impact = Pose(0.18f);
            Assert.That(impact.x, Is.GreaterThan(1));
            Assert.That(impact.y, Is.LessThan(1));
            Assert.That(impact.z, Is.LessThan(0));
            var rise = Pose(0.55f);
            Assert.That(rise.y, Is.GreaterThan(1));
            Assert.That(rise.z, Is.GreaterThan(0));
            Assert.That(Pose(1), Is.EqualTo(rest));
        }
    }
}
