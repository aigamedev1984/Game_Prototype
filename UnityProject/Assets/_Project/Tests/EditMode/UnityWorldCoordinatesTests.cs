using NUnit.Framework;
using STL.Adapters.Unity.World;
using STL.Core;
using UnityEngine;

namespace STL.Tests
{
    public sealed class UnityWorldCoordinatesTests
    {
        [Test]
        public void ConvertsLargeAbsoluteCoordinatesAfterDoublePrecisionOriginShift()
        {
            var origin = new WorldPoint(731870.3049, 4296985.2767, 136.374);
            var point = new WorldPoint(731880.3049, 4297005.2767, 138.874);

            Vector3 unity = UnityWorldCoordinates.ToUnityPosition(point, origin);

            Assert.That(unity.x, Is.EqualTo(10f).Within(0.001f));
            Assert.That(unity.y, Is.EqualTo(2.5f).Within(0.001f));
            Assert.That(unity.z, Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void RoundTripsLocalUnityPositionThroughDeclaredOrigin()
        {
            var origin = new WorldPoint(731870.0, 4296985.0, 136.0);
            var unity = new Vector3(-125.5f, 4.25f, 80.75f);

            WorldPoint world = UnityWorldCoordinates.ToWorldPoint(unity, origin);
            Vector3 roundTrip = UnityWorldCoordinates.ToUnityPosition(world, origin);

            Assert.That(roundTrip.x, Is.EqualTo(unity.x).Within(0.0001f));
            Assert.That(roundTrip.y, Is.EqualTo(unity.y).Within(0.0001f));
            Assert.That(roundTrip.z, Is.EqualTo(unity.z).Within(0.0001f));
        }

        [Test]
        public void RejectsCoordinatesOutsideUnityFloatRange()
        {
            var origin = new WorldPoint(0, 0, 0);
            var point = new WorldPoint((double)float.MaxValue * 2.0, 0, 0);

            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => UnityWorldCoordinates.ToUnityPosition(point, origin));
        }
    }
}
