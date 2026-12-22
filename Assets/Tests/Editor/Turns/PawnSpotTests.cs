using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class PawnSpotTests
    {
        private const float PawnWidth = 0.58f;
        private static readonly Vector2 Space = new(1f, 1.45f);

        [Test]
        public void ASinglePawnStandsInTheMiddleAtFullSize()
        {
            Assert.That(PawnSpot.Of(0, 1).Offset, Is.EqualTo(Vector3.zero));
            Assert.That(PawnSpot.Of(0, 1).Size, Is.EqualTo(1f));
        }

        [TestCase(2), TestCase(3), TestCase(4), TestCase(5), TestCase(6), TestCase(7), TestCase(8), TestCase(9)]
        public void PawnsNeverOverlapOrLeaveTheirSpace(int count)
        {
            List<PawnSpot> spots = Enumerable.Range(0, count).Select(place => PawnSpot.Of(place, count)).ToList();
            float width = PawnWidth * spots[0].Size;
            Assert.That(spots.Select(spot => spot.Size), Has.All.EqualTo(spots[0].Size));

            for (int one = 0; one < count; one++)
            {
                Assert.That(Mathf.Abs(spots[one].Offset.x) + width / 2f, Is.LessThanOrEqualTo(Space.x / 2f));
                Assert.That(Mathf.Abs(spots[one].Offset.z) + width / 2f, Is.LessThanOrEqualTo(Space.y / 2f));
                for (int other = one + 1; other < count; other++)
                    Assert.That((spots[one].Offset - spots[other].Offset).magnitude, Is.GreaterThanOrEqualTo(width));
            }
        }

        [Test]
        public void APlaceBeyondTheLastPawnIsRefused() =>
            Assert.That(() => PawnSpot.Of(3, 3), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
    }
}
