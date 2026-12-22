using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    // A board with the measures of the real one. Space 0 is the corner at the bottom right, and the numbers go around clockwise.
    public sealed class BoardWalkTests
    {
        private const float Edge = 5.5f;

        private static readonly List<Rect> Spaces = LayOut();

        [TestCase(1, 1f, 0f, 0), TestCase(1, -1f, 0f, 2), TestCase(9, -1f, 0f, 10)]
        [TestCase(15, 0f, 1f, 16), TestCase(15, 0f, -1f, 14)]
        [TestCase(25, 1f, 0f, 26), TestCase(35, 0f, -1f, 36)]
        public void AlongASideTheNextSpaceFollows(int from, float x, float y, int expected) =>
            Assert.That(BoardWalk.Find(Spaces, from, new Vector2(x, y)), Is.EqualTo(expected));

        [TestCase(5, 0f, 1f, 25), TestCase(25, 0f, -1f, 5), TestCase(15, 1f, 0f, 35), TestCase(38, -1f, 0f, 12)]
        public void StraightAheadCrossesTheBoard(int from, float x, float y, int expected) =>
            Assert.That(BoardWalk.Find(Spaces, from, new Vector2(x, y)), Is.EqualTo(expected));

        [Test]
        public void WithoutTheCornersTheMarkerStillGetsAroundThem()
        {
            List<Rect> properties = Spaces.GetRange(1, 9);
            properties.AddRange(Spaces.GetRange(11, 9));
            // Space 9 is the ninth, and space 11 comes after it.
            Assert.That(BoardWalk.Find(properties, 8, Vector2.left), Is.EqualTo(9));
            Assert.That(BoardWalk.Find(properties, 9, Vector2.down), Is.EqualTo(8));
        }

        [Test]
        public void NothingLiesOutsideTheBoard() =>
            Assert.That(BoardWalk.Find(Spaces, 5, Vector2.down), Is.EqualTo(BoardWalk.Nothing));

        private static List<Rect> LayOut()
        {
            var spaces = new List<Rect>();
            for (int side = 0; side < 4; side++)
                for (int step = 0; step < 10; step++)
                {
                    // The first space of a side is a corner.
                    float along = step == 0 ? Edge : 4.2f - 1.05f * (step - 1);
                    Vector2 size = step == 0 ? new Vector2(1.55f, 1.55f) : side % 2 == 0 ? new Vector2(1.05f, 1.55f) : new Vector2(1.55f, 1.05f);
                    Vector2 middle = side switch
                    {
                        0 => new Vector2(along, -Edge),
                        1 => new Vector2(-Edge, -along),
                        2 => new Vector2(-along, Edge),
                        _ => new Vector2(Edge, along)
                    };
                    spaces.Add(new Rect(middle - size * 0.5f, size));
                }
            return spaces;
        }
    }
}
