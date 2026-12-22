using GameControls;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class LetterCaseTests
    {
        [Test]
        public void AWordStartsWithACapital()
        {
            var letters = new LetterCase(onlyCapitals: false);
            Assert.That(letters.IsCapital, Is.True);

            letters.Follow("A");
            Assert.That(letters.IsCapital, Is.False);
            letters.Follow("Anna ");
            Assert.That(letters.IsCapital, Is.True);
            letters.Follow(string.Empty);
            Assert.That(letters.IsCapital, Is.True);
        }

        [Test]
        public void ShiftIsForOneLetter()
        {
            var letters = new LetterCase(onlyCapitals: false);
            letters.Follow("Mc");
            letters.Switch();
            Assert.That(letters.IsCapital, Is.True);

            letters.Follow("McD");
            Assert.That(letters.IsCapital, Is.False);
        }

        [Test]
        public void ARoomCodeHasOnlyCapitals()
        {
            var letters = new LetterCase(onlyCapitals: true);
            letters.Follow("AB");
            Assert.That(letters.IsCapital, Is.True);
            letters.Switch();
            Assert.That(letters.IsCapital, Is.True);
        }
    }
}
