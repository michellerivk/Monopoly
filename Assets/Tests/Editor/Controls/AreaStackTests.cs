using GameControls;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AreaStackTests
    {
        private readonly AreaStack<string> areas = new();

        [TearDown]
        public void CloseAll()
        {
            areas.Close("menu");
            areas.Close("settings");
        }

        [Test]
        public void TheAreaThatOpenedLastIsOnTop()
        {
            Assert.That(areas.Top, Is.Null);

            areas.Open("menu");
            areas.Open("settings");
            Assert.That(areas.Top, Is.EqualTo("settings"));

            areas.Close("settings");
            Assert.That(areas.Top, Is.EqualTo("menu"));
        }

        [Test]
        public void ClosingAnAreaBelowLeavesTheTopAlone()
        {
            areas.Open("menu");
            areas.Open("settings");
            areas.Close("menu");
            Assert.That(areas.Top, Is.EqualTo("settings"));

            areas.Close("settings");
            Assert.That(areas.Top, Is.Null);
        }

        [Test]
        public void OpeningTwiceCountsOnce()
        {
            areas.Open("menu");
            areas.Open("settings");
            areas.Open("menu");
            Assert.That(areas.Top, Is.EqualTo("menu"));

            areas.Close("menu");
            Assert.That(areas.Top, Is.EqualTo("settings"));
        }
    }
}
