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

            areas.Open("menu", 0);
            areas.Open("settings", 0);
            Assert.That(areas.Top, Is.EqualTo("settings"));

            areas.Close("settings");
            Assert.That(areas.Top, Is.EqualTo("menu"));
        }

        [Test]
        public void ClosingAnAreaBelowLeavesTheTopAlone()
        {
            areas.Open("menu", 0);
            areas.Open("settings", 0);
            areas.Close("menu");
            Assert.That(areas.Top, Is.EqualTo("settings"));

            areas.Close("settings");
            Assert.That(areas.Top, Is.Null);
        }

        [Test]
        public void OpeningTwiceCountsOnce()
        {
            areas.Open("menu", 0);
            areas.Open("settings", 0);
            areas.Open("menu", 0);
            Assert.That(areas.Top, Is.EqualTo("menu"));

            areas.Close("menu");
            Assert.That(areas.Top, Is.EqualTo("settings"));
        }

        [Test]
        public void AHigherLayerStaysOnTopOfWhatOpensLater()
        {
            areas.Open("settings", 95);
            areas.Open("menu", 0);
            Assert.That(areas.Top, Is.EqualTo("settings"));

            areas.Close("settings");
            Assert.That(areas.Top, Is.EqualTo("menu"));
        }
    }
}
