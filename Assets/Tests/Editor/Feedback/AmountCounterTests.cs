using GameFeedback;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AmountCounterTests
    {
        private readonly CountFeel feel = new();
        private AmountCounter counter;

        [SetUp]
        public void StartWithMoney()
        {
            counter = new AmountCounter(feel);
            counter.Set(1500);
        }

        [Test]
        public void ANewAmountIsCountedAndItsChangeFadesAway()
        {
            counter.CountTo(1700);
            Assert.That(counter.Shown, Is.EqualTo(1500));
            Assert.That(counter.Change, Is.EqualTo(200));

            counter.Advance(feel.CountSeconds / 2f);
            Assert.That(counter.Shown, Is.GreaterThan(1500).And.LessThan(1700));
            Assert.That(counter.ChangeVisibility, Is.EqualTo(1f));

            counter.Advance(feel.CountSeconds);
            Assert.That(counter.Shown, Is.EqualTo(1700));
            counter.Advance(feel.ChangeSeconds);
            Assert.That(counter.IsMoving, Is.False);
        }

        [Test]
        public void ChangesOfTheSameMomentAreShownAsOne()
        {
            counter.CountTo(1450);
            counter.CountTo(1400);
            Assert.That(counter.Change, Is.EqualTo(-100));

            counter.Advance(0.1f);
            counter.CountTo(1600);
            Assert.That(counter.Change, Is.EqualTo(200));
        }

        [Test]
        public void ARestoredAmountIsShownAtOnce()
        {
            counter.CountTo(1700);
            counter.Advance(0.1f);
            counter.Set(900);

            Assert.That(counter.Shown, Is.EqualTo(900));
            Assert.That(counter.IsMoving, Is.False);
        }

        [TestCase(200, "+$200")]
        [TestCase(-1050, "-$1,050")]
        public void AChangeIsWrittenWithItsSign(int change, string text) =>
            Assert.That(MoneyText.FormatChange(change), Is.EqualTo(text));
    }
}
