using GameControls;
using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class DirectionSearchTests
    {
        private static readonly Rect Middle = Button(0f, 0f);
        // Left, right, above, below, and one far above.
        private static readonly Rect[] Around =
            { Button(-200f, 0f), Button(200f, 0f), Button(0f, 80f), Button(0f, -80f), Button(0f, 160f) };

        [TestCase(-1f, 0f, 0), TestCase(1f, 0f, 1), TestCase(0f, 1f, 2), TestCase(0f, -1f, 3)]
        public void EachDirectionFindsTheNearestButton(float x, float y, int expected) =>
            Assert.That(DirectionSearch.Find(Middle, new Vector2(x, y), Around), Is.EqualTo(expected));

        [Test]
        public void ATiltedStickCountsAsItsStrongerDirection() =>
            Assert.That(DirectionSearch.Find(Middle, new Vector2(0.4f, 0.9f), Around), Is.EqualTo(2));

        [Test]
        public void NothingIsFoundAtTheEdge()
        {
            Assert.That(DirectionSearch.Find(Around[0], Vector2.left, new[] { Middle }), Is.EqualTo(DirectionSearch.Nothing));
            Assert.That(DirectionSearch.Find(Middle, Vector2.left, new Rect[0]), Is.EqualTo(DirectionSearch.Nothing));
        }

        [Test]
        public void BelowAWideSliderComesTheNextRowAndNotTheOneAfter()
        {
            var slider = new Rect(-300f, 100f, 600f, 40f);
            Rect[] rows = { Button(220f, -80f), Button(220f, 0f) };

            Assert.That(DirectionSearch.Find(slider, Vector2.down, rows), Is.EqualTo(1));
        }

        [Test]
        public void WithoutADirectionNothingIsFound() =>
            Assert.That(DirectionSearch.Find(Middle, Vector2.zero, Around), Is.EqualTo(DirectionSearch.Nothing));

        private static Rect Button(float x, float y) => new(x - 50f, y - 20f, 100f, 40f);
    }
}
