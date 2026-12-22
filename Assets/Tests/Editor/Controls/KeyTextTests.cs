using GameControls;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class KeyTextTests
    {
        [Test]
        public void TheFirstKeyReplacesTheOldNumber()
        {
            var text = new KeyText("150", 10);
            Assert.That(text.Value, Is.EqualTo("150"));

            text.Add("2");
            text.Add("0");
            Assert.That(text.Value, Is.EqualTo("20"));
        }

        [Test]
        public void ErasingFirstClearsTheOldNumber()
        {
            var text = new KeyText("150", 10);
            text.Erase();
            Assert.That(text.Value, Is.Empty);

            text.Erase();
            Assert.That(text.Value, Is.Empty);
        }

        [Test]
        public void ErasingRemovesOneKeyAtATime()
        {
            var text = new KeyText(null, 10);
            text.Add("7");
            text.Add("5");
            text.Erase();
            Assert.That(text.Value, Is.EqualTo("7"));
        }

        [Test]
        public void ALongNumberStopsAtTheLimit()
        {
            var text = new KeyText(string.Empty, 3);
            for (int key = 0; key < 5; key++) text.Add("9");
            Assert.That(text.Value, Is.EqualTo("999"));

            var unlimited = new KeyText(string.Empty, 0);
            for (int key = 0; key < 5; key++) unlimited.Add("9");
            Assert.That(unlimited.Value, Is.EqualTo("99999"));
        }
    }
}
